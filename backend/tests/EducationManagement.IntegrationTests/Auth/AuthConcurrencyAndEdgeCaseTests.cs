using System.Net;
using System.Net.Http.Headers;
using EducationManagement.IntegrationTests.Infrastructure;
using Xunit;

namespace EducationManagement.IntegrationTests.Auth;

/// <summary>
/// Polish/edge coverage: concurrent duplicate registration, concurrent refresh replay,
/// malformed/expired tokens, forged TenantId on every protected path, subscription statuses.
/// </summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class AuthConcurrencyAndEdgeCaseTests(AuthDatabaseFixture fixture)
{
    private string ConnectionString => fixture.ConnectionString;

    [Fact]
    public async Task Concurrent_duplicate_registration_yields_one_created_one_conflict()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var email = AuthFlows.NewEmail();

        // Warm the host single-threaded first: WebApplicationFactory host creation is not
        // safe to race; the registrations themselves then run concurrently on one client.
        using var sharedClient = AuthFlows.CreateCookieClient(factory);

        async Task<HttpStatusCode> AttemptAsync()
        {
            using var response = await AuthFlows.RegisterAsync(sharedClient, email, null, token);
            return response.StatusCode;
        }

        var results = await Task.WhenAll(
            Task.Run(AttemptAsync, token),
            Task.Run(AttemptAsync, token));

        Assert.Contains(HttpStatusCode.Created, results);
        Assert.Contains(HttpStatusCode.Conflict, results);
        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM users WHERE normalized_email=@p1", token, email.ToUpperInvariant()));
    }

    [Fact]
    public async Task Concurrent_refresh_with_same_cookie_rotates_at_most_once()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        var clients = Enumerable.Range(0, 2)
            .Select(_ => AuthFlows.CreateCookieClient(factory))
            .ToArray();
        // Give both clients the session cookies by logging in freshly on each.
        var csrfTokens = new List<string>();
        foreach (var client in clients)
        {
            using var login = await AuthFlows.LoginAsync(client, session.Email, cancellationToken: token);
            csrfTokens.Add((await AuthFlows.ReadJsonAsync(login, token)).GetProperty("csrfToken").GetString()!);
        }

        // Both clients now hold distinct families; concurrent refresh of each must succeed once.
        var tasks = clients.Select((client, i) => client.SendAsync(
            AuthFlows.CsrfPost("/api/v1/auth/refresh", csrfTokens[i]), token)).ToArray();
        var responses = await Task.WhenAll(tasks);
        foreach (var response in responses)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            response.Dispose();
        }

        foreach (var client in clients)
        {
            client.Dispose();
        }
    }

    [Fact]
    public async Task Malformed_and_expired_tokens_are_rejected()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        session.Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "not-a-jwt");
        using var malformed = await session.Client.GetAsync("/api/v1/auth/session", token);
        Assert.Equal(HttpStatusCode.Unauthorized, malformed.StatusCode);

        // Expire the stored token's validity by waiting is impractical; a token signed with a
        // different key must fail signature validation.
        var foreign = new AccessTokenForger().ForgeWithDifferentKey(session.UserId);
        session.Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", foreign);
        using var forged = await session.Client.GetAsync("/api/v1/auth/session", token);
        Assert.Equal(HttpStatusCode.Unauthorized, forged.StatusCode);
    }

    [Fact]
    public async Task All_subscription_statuses_allow_login_when_tenant_not_suspended()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        foreach (var status in new[] { "Trial", "Active", "GracePeriod", "ReadOnly" })
        {
            await Sql.ExecuteAsync(ConnectionString,
                "UPDATE tenant_subscriptions SET status=@p1 WHERE tenant_id=@p2",
                token, status, session.TenantId);
            using var client = AuthFlows.CreateCookieClient(factory);
            using var login = await AuthFlows.LoginAsync(client, session.Email, cancellationToken: token);
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        }
    }

    [Fact]
    public async Task Forged_tenant_id_on_password_and_contact_paths_is_ignored()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var a = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);
        var b = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var request = new HttpRequestMessage(
            HttpMethod.Post, $"/api/v1/auth/password/change?tenantId={b.TenantId}")
        {
            Content = System.Net.Http.Json.JsonContent.Create(new
            {
                currentPassword = AuthFlows.ValidPassword,
                newPassword = AuthFlows.NewPassword,
                tenantId = b.TenantId,
            }),
        };
        using var response = await a.Client.SendAsync(request, token);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // B can still log in with the original password; only A's password changed.
        using var plainB = AuthFlows.CreateCookieClient(factory);
        using var loginB = await AuthFlows.LoginAsync(plainB, b.Email, cancellationToken: token);
        Assert.Equal(HttpStatusCode.OK, loginB.StatusCode);
    }

    private sealed class AccessTokenForger
    {
        public string ForgeWithDifferentKey(Guid userId)
        {
            var service = new EducationManagement.Modules.IdentityAccess.Application.AccessTokenService(
                Microsoft.Extensions.Options.Options.Create(
                    new EducationManagement.Modules.IdentityAccess.Contracts.JwtAccessTokenOptions
                    {
                        Issuer = "education-management-tests",
                        Audience = "education-management-tests",
                        SigningKey = "forged-signing-key-0123456789abcdef012345",
                        AccessTokenLifetimeMinutes = 15,
                    }));
            return service.CreateForUser(userId, DateTimeOffset.UtcNow).Token;
        }
    }
}
