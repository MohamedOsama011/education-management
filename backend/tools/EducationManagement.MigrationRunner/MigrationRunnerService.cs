using EducationManagement.MigrationRunner.Provisioning;
using EducationManagement.Modules.IdentityAccess.Infrastructure;
using EducationManagement.Modules.PlatformOperations.Infrastructure;
using EducationManagement.Modules.TenantWorkspace.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EducationManagement.MigrationRunner;

/// <summary>
/// Applies per-module migration histories in the approved staged order inside the shared
/// <c>public</c> schema, serialized by a shared PostgreSQL advisory lock. This runner is invoked
/// at deployment time only — never from API startup — and performs no runtime DDL afterwards.
/// Staged order: Identity &amp; Access (<c>users</c>, <c>refresh_tokens</c>) → Tenant Workspace
/// (<c>tenants</c>) → Identity &amp; Access (<c>tenant_memberships</c>) → Platform Operations
/// (<c>plans</c>, <c>tenant_subscriptions</c>, <c>audit_logs</c>).
/// </summary>
public static class MigrationRunnerService
{
    public const string StagedIdentityTarget = "InitialUsersAndRefreshTokens";

    private const string AdvisoryLockKey = "education_management_sprint2_migrations";

    public static async Task ApplyAsync(
        string connectionString,
        string? planCode,
        string? planName,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        if ((planCode is null) != (planName is null))
        {
            throw new InvalidOperationException(
                "Plan provisioning requires both the approved plan code and plan name, or neither.");
        }

        await using var lockConnection = new NpgsqlConnection(connectionString);
        await lockConnection.OpenAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using (var lockCommand = new NpgsqlCommand(
                             "SELECT pg_advisory_lock(hashtext($1))", lockConnection))
            {
                lockCommand.Parameters.AddWithValue(AdvisoryLockKey);
                await lockCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await ApplyStagedAsync(connectionString, cancellationToken).ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(planCode) && !string.IsNullOrWhiteSpace(planName))
            {
                var platformOptions = new DbContextOptionsBuilder<PlatformOperationsDbContext>()
                    .UseNpgsql(connectionString)
                    .Options;
                await using var platform = new PlatformOperationsDbContext(platformOptions);
                await PlanProvisioning.EnsureSinglePlanAsync(
                    platform, planCode, planName, DateTimeOffset.UtcNow, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            // Best-effort unlock; closing the session also releases the advisory lock.
            try
            {
                await using var unlockCommand = new NpgsqlCommand(
                    "SELECT pg_advisory_unlock(hashtext($1))", lockConnection);
                unlockCommand.Parameters.AddWithValue(AdvisoryLockKey);
                await unlockCommand.ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // Session teardown releases the lock; never mask a migration failure with unlock errors.
            }
        }
    }

    private static async Task ApplyStagedAsync(string connectionString, CancellationToken cancellationToken)
    {
        var identityOptions = new DbContextOptionsBuilder<IdentityAccessDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        // Idempotency: once the follow-up tenant_memberships migration is applied, the staged
        // target migration must not be re-applied (EF would migrate down).
        var membershipsApplied = false;
        await using (var probe = new IdentityAccessDbContext(identityOptions))
        {
            var applied = await probe.Database.GetAppliedMigrationsAsync(cancellationToken).ConfigureAwait(false);
            membershipsApplied = applied.Any(id => id.EndsWith("_AddTenantMemberships", StringComparison.Ordinal));
        }

        if (!membershipsApplied)
        {
            await using (var identity = new IdentityAccessDbContext(identityOptions))
            {
                await identity.Database.MigrateAsync(StagedIdentityTarget, cancellationToken).ConfigureAwait(false);
            }

            var tenantOptions = new DbContextOptionsBuilder<TenantWorkspaceDbContext>()
                .UseNpgsql(connectionString)
                .Options;
            await using (var tenantWorkspace = new TenantWorkspaceDbContext(tenantOptions))
            {
                await tenantWorkspace.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var identity = new IdentityAccessDbContext(identityOptions))
            {
                await identity.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        var platformOptions = new DbContextOptionsBuilder<PlatformOperationsDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        await using var platform = new PlatformOperationsDbContext(platformOptions);
        await platform.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
    }
}
