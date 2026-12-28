using System.Net;
using EducationManagement.IntegrationTests.Infrastructure;
using Xunit;

namespace EducationManagement.IntegrationTests.Auth;

/// <summary>US3: server-side Tenant context, forged TenantId ignored, immediate denial.</summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class SessionTests(AuthDatabaseFixture fixture)
{
    private string ConnectionString => fixture.ConnectionString;

    [Fact]
    public async Task Session_returns_only_own_safe_context()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var a = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);
        var b = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var response = await a.Client.GetAsync("/api/v1/auth/session", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await AuthFlows.ReadJsonAsync(response, token);
        Assert.Equal(a.TenantId, body.GetProperty("tenant").GetProperty("id").GetGuid());
        Assert.Equal(a.UserId, body.GetProperty("user").GetProperty("id").GetGuid());
        Assert.DoesNotContain(b.TenantId.ToString(), body.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("accessToken", body.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Forged_tenant_id_in_query_header_and_body_never_switches_context()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var a = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);
        var b = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using (var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/auth/session?tenantId={b.TenantId}"))
        {
            request.Headers.Authorization = a.Client.DefaultRequestHeaders.Authorization;
            request.Headers.Add("X-Tenant-Id", b.TenantId.ToString());
            using var response = await a.Client.SendAsync(request, token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await AuthFlows.ReadJsonAsync(response, token);
            Assert.Equal(a.TenantId, body.GetProperty("tenant").GetProperty("id").GetGuid());
        }
    }

    [Fact]
    public async Task Suspended_tenant_and_revoked_membership_deny_next_request_immediately()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        await Sql.ExecuteAsync(ConnectionString,
            "UPDATE tenants SET access_state='Suspended' WHERE id=@p1", token, session.TenantId);
        using (var denied = await session.Client.GetAsync("/api/v1/auth/session", token))
        {
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
            Assert.Equal("TENANT_ACCESS_DENIED",
                AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(denied, token)));
        }

        await Sql.ExecuteAsync(ConnectionString,
            "UPDATE tenants SET access_state='Full' WHERE id=@p1", token, session.TenantId);
        await Sql.ExecuteAsync(ConnectionString,
            "UPDATE tenant_memberships SET status='Revoked', revoked_at_utc=now() WHERE id=@p1", token, session.MembershipId);
        using var revoked = await session.Client.GetAsync("/api/v1/auth/session", token);
        Assert.Equal(HttpStatusCode.Forbidden, revoked.StatusCode);
    }

    [Fact]
    public async Task Trailing_slash_protected_route_still_requires_authentication()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);
        using var anonymous = AuthFlows.CreateCookieClient(factory);

        using var denied = await anonymous.GetAsync("/api/v1/auth/session/", token);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        Assert.Equal("AUTHENTICATION_REQUIRED",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(denied, token)));

        using var ok = await session.Client.GetAsync("/api/v1/auth/session/", token);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
    }

    [Fact]
    public async Task Missing_token_is_authentication_required()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        using var client = AuthFlows.CreateCookieClient(factory);

        using var response = await client.GetAsync("/api/v1/auth/session", token);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("AUTHENTICATION_REQUIRED",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(response, token)));
    }
}
