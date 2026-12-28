using System.Net;
using System.Net.Http.Json;
using EducationManagement.IntegrationTests.Infrastructure;
using Npgsql;
using Xunit;

namespace EducationManagement.IntegrationTests.Security;

/// <summary>
/// Cross-Tenant direct-object attempts on every protected path introduced by this feature,
/// plus database invariant rejection of a second active membership/owner/Tenant.
/// </summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class TenantIsolationTests(AuthDatabaseFixture fixture)
{
    private string ConnectionString => fixture.ConnectionString;

    [Fact]
    public async Task Protected_writes_by_tenant_a_never_touch_tenant_b()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var a = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);
        var b = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        // Tenant A changes its own password; Tenant B credentials remain usable.
        using (var response = await a.Client.PostAsJsonAsync(
                   "/api/v1/auth/password/change",
                   new { currentPassword = AuthFlows.ValidPassword, newPassword = AuthFlows.NewPassword },
                   token))
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        using var loginB = AuthFlows.CreateCookieClient(factory);
        using var responseB = await AuthFlows.LoginAsync(loginB, b.Email, cancellationToken: token);
        Assert.Equal(HttpStatusCode.OK, responseB.StatusCode);

        // Tenant A (now with new password) cannot use Tenant B's id anywhere it matters:
        // contact change applies only to the authenticated user.
        var a2Client = AuthFlows.CreateCookieClient(factory);
        using var loginA = await AuthFlows.LoginAsync(a2Client, a.Email, AuthFlows.NewPassword, token);
        Assert.Equal(HttpStatusCode.OK, loginA.StatusCode);
        var loginBody = await AuthFlows.ReadJsonAsync(loginA, token);
        a2Client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", loginBody.GetProperty("accessToken").GetString());
        var newEmail = AuthFlows.NewEmail();
        using var patch = new HttpRequestMessage(HttpMethod.Patch, "/api/v1/account/contact-details")
        {
            Content = JsonContent.Create(new
            {
                currentPassword = AuthFlows.NewPassword,
                email = newEmail,
                tenantId = b.TenantId,
            }),
        };
        using var patchResponse = await a2Client.SendAsync(patch, token);
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);
        Assert.Equal(0, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM users WHERE email=@p1 AND id=@p2", token, newEmail, b.UserId));
    }

    [Fact]
    public async Task Database_rejects_second_active_membership_owner_and_tenant()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await Sql.ExecuteAsync(ConnectionString,
                "INSERT INTO tenant_memberships (tenant_id, user_id, membership_type, status) VALUES (@p1, @p2, 'Assistant', 'Active')",
                token, session.TenantId, session.UserId);
        });

        await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await Sql.ExecuteAsync(ConnectionString,
                "INSERT INTO tenants (owner_user_id, name) VALUES (@p1, 'Second')",
                token, session.UserId);
        });
    }
}
