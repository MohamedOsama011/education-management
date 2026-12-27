using System.Net;
using EducationManagement.IntegrationTests.Infrastructure;
using Xunit;

namespace EducationManagement.IntegrationTests.Security;

/// <summary>US6: CSRF zero-state-change, strict CORS, rate limiting with spoofed forwarding headers.</summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class CsrfCorsRateLimitTests(AuthDatabaseFixture fixture)
{
    private string ConnectionString => fixture.ConnectionString;

    [Fact]
    public async Task Invalid_csrf_on_logout_changes_nothing()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var request = AuthFlows.CsrfPost("/api/v1/auth/logout", "bogus-token");
        using var response = await session.Client.SendAsync(request, token);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("CSRF_VALIDATION_FAILED",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(response, token)));
        Assert.Equal(0, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND revoked_reason='Logout'",
            token, session.UserId));

        // A subsequent valid refresh still works: nothing was rotated or revoked.
        using var refresh = await session.Client.SendAsync(
            AuthFlows.CsrfPost("/api/v1/auth/refresh", session.CsrfToken), token);
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
    }

    [Fact]
    public async Task Cors_allows_only_exact_configured_origin_with_credentials()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        using var client = AuthFlows.CreateCookieClient(factory);

        using (var allowed = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/csrf"))
        {
            allowed.Headers.Add("Origin", "http://localhost:4200");
            using var response = await client.SendAsync(allowed, token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("http://localhost:4200",
                response.Headers.GetValues("Access-Control-Allow-Origin").Single());
            Assert.Equal("true",
                response.Headers.GetValues("Access-Control-Allow-Credentials").Single());
        }

        foreach (var origin in new[] { "http://evil.example", "null", "http://localhost:4200.evil.example" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/csrf");
            request.Headers.Add("Origin", origin);
            using var response = await client.SendAsync(request, token);
            Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"),
                $"Origin {origin} must not receive CORS permission.");
        }
    }

    [Fact]
    public async Task Login_burst_returns_stable_429_without_issuing_tokens()
    {
        var token = TestContext.Current.CancellationToken;
        var settings = new Dictionary<string, string?>
        {
            ["Auth:RateLimiting:Login:PermitLimit"] = "3",
            ["Auth:RateLimiting:Login:WindowMinutes"] = "5",
        };
        using var factory = new ApiFactory(ConnectionString, additionalSettings: settings);
        using var client = AuthFlows.CreateCookieClient(factory);

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
        {
            using var response = await AuthFlows.LoginAsync(
                client, $"burst-{Guid.NewGuid():N}@example.com", cancellationToken: token);
            statuses.Add(response.StatusCode);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                var problem = await AuthFlows.ReadJsonAsync(response, token);
                Assert.Equal("RATE_LIMIT_EXCEEDED", AuthFlows.ErrorCode(problem));
                Assert.True(response.Headers.Contains("Retry-After"));
                break;
            }
        }

        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
        Assert.Equal(0, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM users WHERE email LIKE 'burst-%@example.com'", token));
    }

    [Fact]
    public async Task Spoofed_forwarded_for_does_not_bypass_rate_limit_partition()
    {
        var token = TestContext.Current.CancellationToken;
        var settings = new Dictionary<string, string?>
        {
            ["Auth:RateLimiting:Login:PermitLimit"] = "2",
            ["Auth:RateLimiting:Login:WindowMinutes"] = "5",
        };
        using var factory = new ApiFactory(ConnectionString, additionalSettings: settings);
        using var client = AuthFlows.CreateCookieClient(factory);

        HttpStatusCode last = HttpStatusCode.OK;
        for (var i = 0; i < 4; i++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
            {
                Content = System.Net.Http.Json.JsonContent.Create(new
                {
                    identifier = $"spoof-{Guid.NewGuid():N}@example.com",
                    password = AuthFlows.ValidPassword,
                }),
            };
            request.Headers.Add("X-Forwarded-For", $"203.0.113.{i}");
            using var response = await client.SendAsync(request, token);
            last = response.StatusCode;
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, last);
    }
}
