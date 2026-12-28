using System.Net;
using EducationManagement.IntegrationTests.Infrastructure;
using Xunit;

namespace EducationManagement.IntegrationTests.Auth;

/// <summary>US4: rotation, linkage, hash-only storage, reuse family revocation, CSRF gate.</summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class RefreshTokenTests(AuthDatabaseFixture fixture)
{
    private string ConnectionString => fixture.ConnectionString;

    [Fact]
    public async Task Refresh_rotates_in_same_family_and_stores_only_hash()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        var before = await Sql.ScalarAsync<string>(ConnectionString,
            "SELECT token_hash FROM refresh_tokens WHERE user_id=@p1 AND revoked_at_utc IS NULL", token, session.UserId);
        Assert.NotNull(before);

        using var refreshResponse = await session.Client.SendAsync(
            AuthFlows.CsrfPost("/api/v1/auth/refresh", session.CsrfToken), token);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        var body = await AuthFlows.ReadJsonAsync(refreshResponse, token);
        Assert.False(body.TryGetProperty("refreshToken", out _));
        Assert.True(body.TryGetProperty("csrfToken", out _));

        var hashes = await Sql.ScalarAsync<string>(ConnectionString,
            "SELECT string_agg(token_hash, ',') FROM refresh_tokens WHERE user_id=@p1", token, session.UserId);
        Assert.NotNull(hashes);
        Assert.Equal(2, hashes.Split(',').Length);
        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND replaced_by_token_id IS NOT NULL",
            token, session.UserId));
    }

    [Fact]
    public async Task Reused_rotated_token_revokes_family_and_leaves_other_family_working()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        // Manual cookie handling (no container) so replaying a rotated cookie is possible.
        using var plainA = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = false });
        using var loginA = await AuthFlows.LoginAsync(plainA, session.Email, cancellationToken: token);
        var csrfA = (await AuthFlows.ReadJsonAsync(loginA, token)).GetProperty("csrfToken").GetString()!;
        var firstCookie = ExtractCookie(loginA, "em_refresh");
        var antiforgeryA = ExtractCookie(loginA, "em_csrf");

        using var plainB = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = false });
        using var loginB = await AuthFlows.LoginAsync(plainB, session.Email, cancellationToken: token);
        var csrfB = (await AuthFlows.ReadJsonAsync(loginB, token)).GetProperty("csrfToken").GetString()!;
        var cookieB = ExtractCookie(loginB, "em_refresh");
        var antiforgeryB = ExtractCookie(loginB, "em_csrf");

        // Rotate family A once; the first cookie is now replaced.
        using (var rotate = RefreshRequest(csrfA, antiforgeryA, firstCookie))
        using (var rotateResponse = await plainA.SendAsync(rotate, token))
        {
            Assert.Equal(HttpStatusCode.OK, rotateResponse.StatusCode);
        }

        // Replay the rotated cookie: reuse detection must fire.
        using var replay = RefreshRequest(csrfA, antiforgeryA, firstCookie);
        using var reuseResponse = await plainA.SendAsync(replay, token);
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);
        Assert.Equal("REFRESH_TOKEN_REUSED",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(reuseResponse, token)));

        // Whole family A is revoked with ReuseDetected; family B still rotates.
        Assert.True(await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND revoked_reason='ReuseDetected'",
            token, session.UserId) >= 1);

        using var refreshB = RefreshRequest(csrfB, antiforgeryB, cookieB);
        using var refreshBResponse = await plainB.SendAsync(refreshB, token);
        Assert.Equal(HttpStatusCode.OK, refreshBResponse.StatusCode);
    }

    private static string ExtractCookie(HttpResponseMessage response, string name)
    {
        var header = response.Headers.GetValues("Set-Cookie")
            .Single(value => value.StartsWith(name + "=", StringComparison.Ordinal));
        return header.Split(';')[0];
    }

    private static HttpRequestMessage RefreshRequest(string csrfToken, string antiforgeryCookie, string refreshCookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        request.Headers.Add("X-CSRF-TOKEN", csrfToken);
        request.Headers.Add("Cookie", $"{refreshCookie}; {antiforgeryCookie}");
        return request;
    }

    [Fact]
    public async Task Revoked_token_presentation_is_treated_as_reuse()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var plain = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = false });
        using var login = await AuthFlows.LoginAsync(plain, session.Email, cancellationToken: token);
        var csrf = (await AuthFlows.ReadJsonAsync(login, token)).GetProperty("csrfToken").GetString()!;
        var refreshCookie = ExtractCookie(login, "em_refresh");
        var antiforgeryCookie = ExtractCookie(login, "em_csrf");

        using (var logout = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout"))
        {
            logout.Headers.Add("X-CSRF-TOKEN", csrf);
            logout.Headers.Add("Cookie", $"{refreshCookie}; {antiforgeryCookie}");
            using var logoutResponse = await plain.SendAsync(logout, token);
            Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        }

        using var replay = RefreshRequest(csrf, antiforgeryCookie, refreshCookie);
        using var reuseResponse = await plain.SendAsync(replay, token);
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);
        Assert.Equal("REFRESH_TOKEN_REUSED",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(reuseResponse, token)));
    }

    [Fact]
    public async Task Eligibility_failure_on_refresh_clears_cookie_and_issues_no_tokens()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        await Sql.ExecuteAsync(ConnectionString,
            "UPDATE tenants SET access_state='Suspended' WHERE id=@p1", token, session.TenantId);

        using var response = await session.Client.SendAsync(
            AuthFlows.CsrfPost("/api/v1/auth/refresh", session.CsrfToken), token);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("INVALID_CREDENTIALS",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(response, token)));

        var setCookies = response.Headers.TryGetValues("Set-Cookie", out var values)
            ? string.Join(";", values)
            : string.Empty;
        Assert.Contains("em_refresh=", setCookies, StringComparison.Ordinal);
        Assert.Equal(0, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND replaced_by_token_id IS NOT NULL",
            token, session.UserId));
    }

    [Fact]
    public async Task Missing_or_invalid_csrf_blocks_refresh_without_state_change()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        var activeBefore = await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND revoked_at_utc IS NULL AND replaced_by_token_id IS NULL",
            token, session.UserId);

        using var response = await session.Client.PostAsync("/api/v1/auth/refresh", null, token);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("CSRF_VALIDATION_FAILED",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(response, token)));

        var activeAfter = await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND revoked_at_utc IS NULL AND replaced_by_token_id IS NULL",
            token, session.UserId);
        Assert.Equal(activeBefore, activeAfter);
    }

    [Fact]
    public async Task Refresh_without_cookie_is_invalid()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);
        using var plain = AuthFlows.CreateCookieClient(factory);

        // Bootstrap a CSRF pair on the plain client, then refresh with no refresh cookie.
        using var csrf = await plain.GetAsync("/api/v1/auth/csrf", token);
        var csrfToken = (await AuthFlows.ReadJsonAsync(csrf, token)).GetProperty("csrfToken").GetString()!;
        using var response = await plain.SendAsync(AuthFlows.CsrfPost("/api/v1/auth/refresh", csrfToken), token);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("REFRESH_TOKEN_INVALID",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(response, token)));
    }
}
