using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.PlatformOperations.Contracts;
using EducationManagement.Modules.TenantWorkspace.Contracts;

namespace EducationManagement.API.Auth;

/// <summary>Atomic signup result before DTO mapping.</summary>
public sealed record SignupResult(
    CreatedUser User,
    TenantSummary Tenant,
    MembershipSummary Membership,
    SubscriptionSummary Subscription);

/// <summary>
/// Teacher signup orchestration in the API composition layer: one shared PostgreSQL transaction
/// (ADR-003 coordinator) running User → Tenant → Owner membership → Trial subscription → audit,
/// using only module public contracts. Any failure rolls back every participating write.
/// </summary>
public sealed class TeacherSignupOrchestrator(
    IPostgresTransactionCoordinator coordinator,
    IUserProvisioner userProvisioner,
    ITenantProvisioner tenantProvisioner,
    IMembershipProvisioner membershipProvisioner,
    IPlanDirectory planDirectory,
    ISubscriptionProvisioner subscriptionProvisioner,
    IAuditWriter auditWriter)
{
    public async Task<SignupResult> RegisterAsync(
        NormalizedContactIdentifiers identifiers,
        string password,
        string tenantName,
        DateTimeOffset now,
        Guid? correlationId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(identifiers);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        ArgumentException.ThrowIfNullOrWhiteSpace(tenantName);

        var userId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var membershipId = Guid.NewGuid();
        var subscriptionId = Guid.NewGuid();

        return await coordinator.ExecuteAsync(async (_, token) =>
        {
            var plan = await planDirectory.GetActivePlanAsync(token).ConfigureAwait(false)
                ?? throw new InvalidOperationException("The single approved active plan is not provisioned.");

            var createdUser = await userProvisioner.CreateUserAsync(
                new CreateUserCommand(identifiers, password, now, userId), token).ConfigureAwait(false);

            var tenant = await tenantProvisioner.CreateTenantAsync(
                new CreateTenantCommand(tenantId, userId, tenantName, now), token).ConfigureAwait(false);

            var membership = await membershipProvisioner.CreateOwnerMembershipAsync(
                tenantId, userId, membershipId, now, token).ConfigureAwait(false);

            var subscription = await subscriptionProvisioner.CreateTrialAsync(
                tenantId, plan.Id, subscriptionId, now, token).ConfigureAwait(false);

            await auditWriter.WriteAsync(
                new AuditWriteRequest(
                    TenantId: tenantId,
                    ActorUserId: userId,
                    ActorMembershipId: membershipId,
                    PlatformAdminUserId: null,
                    Action: AuditActions.AccountCreated,
                    EntityType: "User",
                    EntityId: userId,
                    BeforeJson: null,
                    AfterJson: "{\"accessState\":\"Full\",\"subscriptionStatus\":\"Trial\"}",
                    Reason: null,
                    OccurredAtUtc: now,
                    CorrelationId: correlationId,
                    ClientIp: null),
                token).ConfigureAwait(false);

            return new SignupResult(createdUser, tenant, membership, subscription);
        }, cancellationToken).ConfigureAwait(false);
    }
}
