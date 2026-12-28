using EducationManagement.Modules.IdentityAccess.Infrastructure;
using EducationManagement.Modules.PlatformOperations.Domain;
using EducationManagement.Modules.PlatformOperations.Infrastructure;
using EducationManagement.Modules.TenantWorkspace.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace EducationManagement.IntegrationTests.Infrastructure;

/// <summary>
/// Provisions the approved Sprint 2 schema exactly once per test run against the real test
/// PostgreSQL database using the approved module migrations in the deployment runner's staged
/// order (Identity &amp; Access users/refresh_tokens → Tenant Workspace tenants → Identity &amp;
/// Access tenant_memberships → Platform Operations), serialized by the shared advisory lock,
/// plus one synthetic active plan row. Tests never create schema ad hoc: every table/constraint
/// comes from the approved migrations.
/// </summary>
public sealed class AuthDatabaseFixture : IAsyncLifetime
{
    public string ConnectionString => TestDatabase.ConnectionString;

    public async ValueTask InitializeAsync()
    {
        await using var lockConnection = new NpgsqlConnection(ConnectionString);
        await lockConnection.OpenAsync(TestContext.Current.CancellationToken).ConfigureAwait(false);
        await using (var lockCommand = new NpgsqlCommand(
                         "SELECT pg_advisory_lock(hashtext('education_management_sprint2_migrations'))",
                         lockConnection))
        {
            await lockCommand.ExecuteNonQueryAsync(TestContext.Current.CancellationToken).ConfigureAwait(false);
        }

        // Deployment-owned application role (synthetic test credential) provisioned before the
        // Platform Operations migration so its insert/select-only grant on audit_logs applies.
        await using (var roleCommand = new NpgsqlCommand(
                         "DO $$ BEGIN IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'education_management_app') THEN CREATE ROLE education_management_app LOGIN PASSWORD 'integration-app-only'; END IF; END $$;",
                         lockConnection))
        {
            await roleCommand.ExecuteNonQueryAsync(TestContext.Current.CancellationToken).ConfigureAwait(false);
        }

        try
        {
            var identityOptions = new DbContextOptionsBuilder<IdentityAccessDbContext>()
                .UseNpgsql(ConnectionString)
                .Options;

            // Idempotent staging: skip the down/up cycle once memberships are applied.
            var membershipsApplied = false;
            await using (var probe = new IdentityAccessDbContext(identityOptions))
            {
                var applied = await probe.Database.GetAppliedMigrationsAsync(TestContext.Current.CancellationToken)
                    .ConfigureAwait(false);
                membershipsApplied = applied.Any(id => id.EndsWith("_AddTenantMemberships", StringComparison.Ordinal));
            }

            if (!membershipsApplied)
            {
                await using (var identity = new IdentityAccessDbContext(identityOptions))
                {
                    await identity.Database.MigrateAsync("InitialUsersAndRefreshTokens", TestContext.Current.CancellationToken)
                        .ConfigureAwait(false);
                }

                var tenantOptions = new DbContextOptionsBuilder<TenantWorkspaceDbContext>()
                    .UseNpgsql(ConnectionString)
                    .Options;
                await using (var tenantWorkspace = new TenantWorkspaceDbContext(tenantOptions))
                {
                    await tenantWorkspace.Database.MigrateAsync(TestContext.Current.CancellationToken).ConfigureAwait(false);
                }

                await using (var identity = new IdentityAccessDbContext(identityOptions))
                {
                    await identity.Database.MigrateAsync(TestContext.Current.CancellationToken).ConfigureAwait(false);
                }
            }

            var platformOptions = new DbContextOptionsBuilder<PlatformOperationsDbContext>()
                .UseNpgsql(ConnectionString)
                .Options;
            await using var platform = new PlatformOperationsDbContext(platformOptions);
            await platform.Database.MigrateAsync(TestContext.Current.CancellationToken).ConfigureAwait(false);

            await EnsureTestPlanAsync(platform).ConfigureAwait(false);
        }
        finally
        {
            await using var unlockCommand = new NpgsqlCommand(
                "SELECT pg_advisory_unlock(hashtext('education_management_sprint2_migrations'))",
                lockConnection);
            await unlockCommand.ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);
        }
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static async Task EnsureTestPlanAsync(PlatformOperationsDbContext platform)
    {
        var existing = await platform.Set<Plan>()
            .FirstOrDefaultAsync(plan => plan.Code == "integration-single-plan", TestContext.Current.CancellationToken)
            .ConfigureAwait(false);
        if (existing is not null)
        {
            return;
        }

        platform.Set<Plan>().Add(new Plan
        {
            Id = Guid.NewGuid(),
            Code = "integration-single-plan",
            Name = "Integration Single Plan",
            MonthlyPrice = 99.00m,
            Currency = "EGP",
            TrialDays = 14,
            GraceDays = 7,
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow,
        });
        await platform.SaveChangesAsync(TestContext.Current.CancellationToken).ConfigureAwait(false);
    }
}

/// <summary>Serializes schema-dependent auth integration tests behind one provisioning pass.</summary>
[CollectionDefinition(Name)]
public sealed class AuthDatabaseCollectionDefinition : ICollectionFixture<AuthDatabaseFixture>
{
    public const string Name = "AuthDatabase";
}
