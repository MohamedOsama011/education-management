using System.Net;
using System.Net.Http.Json;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.IntegrationTests.Infrastructure;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.IdentityAccess.Domain;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EducationManagement.IntegrationTests.Auth;

/// <summary>US4 (logout/revocation): Logout reason, idempotent 204, PasswordChanged/MembershipRevoked hooks.</summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class LogoutAndRevocationTests(AuthDatabaseFixture fixture)
{
    private string ConnectionString => fixture.ConnectionString;

    [Fact]
    public async Task Logout_revokes_family_and_is_idempotent()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using (var logout = await session.Client.SendAsync(
                   AuthFlows.CsrfPost("/api/v1/auth/logout", session.CsrfToken), token))
        {
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        }

        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND revoked_reason='Logout'",
            token, session.UserId));
        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM audit_logs WHERE action='AuthLogout' AND actor_user_id=@p1",
            token, session.UserId));

        // Refresh after logout fails; second logout is still a safe 204.
        using (var refresh = await session.Client.SendAsync(
                   AuthFlows.CsrfPost("/api/v1/auth/refresh", session.CsrfToken), token))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        }

        using (var again = await session.Client.SendAsync(
                   AuthFlows.CsrfPost("/api/v1/auth/logout", session.CsrfToken), token))
        {
            Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        }
    }

    [Fact]
    public async Task Logout_without_csrf_is_forbidden_and_revokes_nothing()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var response = await session.Client.PostAsync("/api/v1/auth/logout", null, token);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("CSRF_VALIDATION_FAILED",
            AuthFlows.ErrorCode(await AuthFlows.ReadJsonAsync(response, token)));
        Assert.Equal(0, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND revoked_reason='Logout'",
            token, session.UserId));
    }

    [Fact]
    public async Task Password_change_revokes_all_tokens_with_password_changed_reason()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var response = await session.Client.PostAsJsonAsync(
            "/api/v1/auth/password/change",
            new { currentPassword = AuthFlows.ValidPassword, newPassword = AuthFlows.NewPassword },
            token);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var revoked = await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND revoked_reason='PasswordChanged'",
            token, session.UserId);
        Assert.True(revoked >= 1, $"Expected PasswordChanged revocations, got {revoked}.");
        Assert.Equal(0, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND revoked_at_utc IS NULL AND replaced_by_token_id IS NULL",
            token, session.UserId));
    }

    [Fact]
    public async Task Membership_revocation_revokes_tokens_with_membership_revoked_reason()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var scope = factory.Services.CreateScope();
        var coordinator = scope.ServiceProvider.GetRequiredService<IPostgresTransactionCoordinator>();
        var provisioner = scope.ServiceProvider.GetRequiredService<IMembershipProvisioner>();
        var auditWriter = scope.ServiceProvider.GetRequiredService<EducationManagement.Modules.PlatformOperations.Contracts.IAuditWriter>();
        var now = DateTimeOffset.UtcNow;
        await coordinator.ExecuteAsync(async (_, ct) =>
        {
            var result = await provisioner.RevokeMembershipAsync(session.MembershipId, now, ct).ConfigureAwait(false);
            await auditWriter.WriteAsync(new EducationManagement.Modules.PlatformOperations.Contracts.AuditWriteRequest(
                TenantId: result.TenantId,
                ActorUserId: result.UserId,
                ActorMembershipId: result.MembershipId,
                PlatformAdminUserId: null,
                Action: EducationManagement.Modules.PlatformOperations.Contracts.AuditActions.RefreshTokenRevoked,
                EntityType: "RefreshToken",
                EntityId: null,
                BeforeJson: null,
                AfterJson: $"{{\"revokedTokenCount\":{result.RevokedTokenCount}}}",
                Reason: RefreshTokenRevocationReasons.MembershipRevoked,
                OccurredAtUtc: now,
                CorrelationId: Guid.NewGuid(),
                ClientIp: null), ct).ConfigureAwait(false);
        }, token);

        Assert.True(await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND revoked_reason='MembershipRevoked'",
            token, session.UserId) >= 1);
        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM audit_logs WHERE action='AuthRefreshTokenRevoked' AND reason='MembershipRevoked' AND actor_user_id=@p1",
            token, session.UserId));
        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM tenant_memberships WHERE id=@p1 AND status='Revoked' AND revoked_at_utc IS NOT NULL",
            token, session.MembershipId));
    }

    [Fact]
    public async Task User_deactivation_revokes_tokens_with_admin_revoked_reason()
    {
        var token = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory(ConnectionString);
        var session = await AuthFlows.CreateAuthenticatedSessionAsync(factory, token);

        using var scope = factory.Services.CreateScope();
        var coordinator = scope.ServiceProvider.GetRequiredService<IPostgresTransactionCoordinator>();
        var deactivation = scope.ServiceProvider.GetRequiredService<IUserDeactivationService>();
        var auditWriter = scope.ServiceProvider.GetRequiredService<EducationManagement.Modules.PlatformOperations.Contracts.IAuditWriter>();
        var now = DateTimeOffset.UtcNow;
        await coordinator.ExecuteAsync(async (_, ct) =>
        {
            var result = await deactivation.DeactivateAsync(session.UserId, now, ct).ConfigureAwait(false);
            await auditWriter.WriteAsync(new EducationManagement.Modules.PlatformOperations.Contracts.AuditWriteRequest(
                TenantId: session.TenantId,
                ActorUserId: result.UserId,
                ActorMembershipId: session.MembershipId,
                PlatformAdminUserId: null,
                Action: EducationManagement.Modules.PlatformOperations.Contracts.AuditActions.RefreshTokenRevoked,
                EntityType: "RefreshToken",
                EntityId: null,
                BeforeJson: null,
                AfterJson: $"{{\"revokedTokenCount\":{result.RevokedTokenCount}}}",
                Reason: RefreshTokenRevocationReasons.AdminRevoked,
                OccurredAtUtc: now,
                CorrelationId: Guid.NewGuid(),
                ClientIp: null), ct).ConfigureAwait(false);
        }, token);

        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM users WHERE id=@p1 AND is_active=false", token, session.UserId));
        Assert.True(await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM refresh_tokens WHERE user_id=@p1 AND revoked_reason='AdminRevoked'",
            token, session.UserId) >= 1);
        Assert.Equal(1, await Sql.CountAsync(ConnectionString,
            "SELECT count(*) FROM audit_logs WHERE action='AuthRefreshTokenRevoked' AND reason='AdminRevoked' AND actor_user_id=@p1",
            token, session.UserId));
    }
}
