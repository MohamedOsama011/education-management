using System.Net;
using System.Net.Http.Headers;
using EducationManagement.IntegrationTests.Infrastructure;
using Xunit;

namespace EducationManagement.IntegrationTests.Auth;

/// <summary>US2: email/mobile login, cookie attributes, uniform non-enumerating failures.</summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class LoginTests(AuthDatabaseFixture fixture)
{
    private string ConnectionString => fixture.ConnectionString;

    [Fact]
    public async Task Login_with_email_sets_refresh_and_antiforgery_cookies_without_refresh_in_body()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        var setCookies = session.LoginBody.GetRawText(); // body is the JSON text; cookies checked below via a fresh login
        Assert.DoesNotContain("em_refresh", setCookies, StringComparison.Ordinal);
        Assert.False(session.LoginBody.TryGetProperty("refreshToken", out _));

        using var client = AuthFlows.CreateCookieClient(factory);
        using var response = await AuthFlows.LoginAsync(client, session.Email, cancellationToken: token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var refreshCookie = response.Headers.GetValues("Set-Cookie")
            .Single(value => value.StartsWith("em_refresh=", StringComparison.Ordinal));
        Assert.Contains("HttpOnly", refreshCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SameSite=Strict", refreshCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/v1/auth", refreshCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Domain=", refreshCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("expires=", refreshCookie, StringComparison.OrdinalIgnoreCase);

        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM users WHERE id=@p1 AND last_login_at_utc IS NOT NULL",
            token, session.UserId));
        Assert.True(await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND revoked_at_utc IS NULL",
            token, session.UserId) >= 1);
        Assert.True(await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM audit_logs WHERE action='AuthLoginSucceeded' AND actor_user_id=@p1",
            token, session.UserId) >= 1);
    }

    [Fact]
    public async Task Login_membership_omits_joined_at_while_session_includes_it()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        Assert.False(session.LoginBody.GetProperty("membership").TryGetProperty("joinedAtUtc", out _));
        Assert.False(session.LoginBody.GetProperty("tenant").TryGetProperty("defaultLateGraceMinutes", out _));

        using var response = await session.Client.GetAsync("/api/v1/auth/session", token);
        var body = await AuthFlows.ReadJsonAsync(response, token);
        Assert.True(body.GetProperty("membership").TryGetProperty("joinedAtUtc", out _));
        Assert.False(body.GetProperty("membership").TryGetProperty("status", out _));
        Assert.True(body.GetProperty("tenant").TryGetProperty("defaultLateGraceMinutes", out _));
    }

    [Fact]
    public async Task Login_with_formatted_phone_equivalent_works()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var client = AuthFlows.CreateCookieClient(factory);
        var formatted = $"+20 {session.Phone[1..3]}-{session.Phone[3..]}";
        using var response = await AuthFlows.LoginAsync(client, formatted, cancellationToken: token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("wrong-password")]
    public async Task Wrong_password_is_uniform_invalid_credentials(string password)
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var client = AuthFlows.CreateCookieClient(factory);
        using var response = await AuthFlows.LoginAsync(client, session.Email, password, token);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await AuthFlows.ReadJsonAsync(response, token);
        Assert.Equal("INVALID_CREDENTIALS", AuthFlows.ErrorCode(problem));
        Assert.DoesNotContain(response.Headers, header => header.Key == "Set-Cookie");
    }

    [Fact]
    public async Task Unknown_malformed_and_inactive_all_map_to_same_uniform_failure()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);
        using var client = AuthFlows.CreateCookieClient(factory);

        foreach (var identifier in new[] { "nobody@example.com", "not-an-identifier@", session.Email })
        {
            using var response = await AuthFlows.LoginAsync(
                client, identifier, identifier == session.Email ? "WrongPass1!" : AuthFlows.ValidPassword, token);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("INVALID_CREDENTIALS",
                AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(response, token)));
        }

        await Sql.ExecuteAsync(ConnectionString,
            "UPDATE users SET is_active=false WHERE id=@p1", token, session.UserId);
        using var inactive = await AuthFlows.LoginAsync(client, session.Email, cancellationToken: token);
        Assert.Equal(HttpStatusCode.Unauthorized, inactive.StatusCode);
        Assert.Equal("INVALID_CREDENTIALS",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(inactive, token)));
    }

    [Fact]
    public async Task Suspended_tenant_login_is_uniform_failure()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        await Sql.ExecuteAsync(ConnectionString,
            "UPDATE tenants SET access_state='Suspended' WHERE id=@p1", token, session.TenantId);
        using var client = AuthFlows.CreateCookieClient(factory);
        using var response = await AuthFlows.LoginAsync(client, session.Email, cancellationToken: token);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("INVALID_CREDENTIALS", AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(response, token)));
    }

    [Fact]
    public async Task Access_token_authenticates_session_and_tampered_token_is_rejected()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using (var ok = await session.Client.GetAsync("/api/v1/auth/session", token))
        {
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }

        session.Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", session.AccessToken + "tamper");
        using var denied = await session.Client.GetAsync("/api/v1/auth/session", token);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        Assert.Equal("AUTHENTICATION_REQUIRED",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(denied, token)));
    }
}
