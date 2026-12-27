using System.Globalization;
using EducationManagement.IntegrationTests.Infrastructure;
using EducationManagement.Modules.AcademicManagement.Infrastructure;
using EducationManagement.Modules.Attendance.Infrastructure;
using EducationManagement.Modules.IdentityAccess.Infrastructure;
using EducationManagement.Modules.PlatformOperations.Infrastructure;
using EducationManagement.Modules.Scheduling.Infrastructure;
using EducationManagement.Modules.StudentPayments.Infrastructure;
using EducationManagement.Modules.TenantWorkspace.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace EducationManagement.IntegrationTests.Persistence;

/// <summary>
/// Proves the persistence foundation after the authorized Sprint 2 schema: every module context
/// resolves; untouched modules still declare no entity; the three Sprint 2 modules declare
/// exactly the approved tables, and the public schema contains only those tables (plus the
/// shared EF migrations history).
/// </summary>
[Trait("Category", "Integration")]
[Collection(AuthDatabaseCollectionDefinition.Name)]
public sealed class DbContextRegistrationTests(AuthDatabaseFixture fixture)
{
    [Fact]
    public void Every_module_context_resolves_with_expected_entities()
    {
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var scope = factory.Services.CreateScope();

        DbContext[] contexts =
        [
            scope.ServiceProvider.GetRequiredService<IdentityAccessDbContext>(),
            scope.ServiceProvider.GetRequiredService<TenantWorkspaceDbContext>(),
            scope.ServiceProvider.GetRequiredService<AcademicManagementDbContext>(),
            scope.ServiceProvider.GetRequiredService<SchedulingDbContext>(),
            scope.ServiceProvider.GetRequiredService<AttendanceDbContext>(),
            scope.ServiceProvider.GetRequiredService<StudentPaymentsDbContext>(),
            scope.ServiceProvider.GetRequiredService<PlatformOperationsDbContext>(),
        ];

        Assert.Equal(7, contexts.Distinct().Count());

        Assert.Equal(
            ["refresh_tokens", "tenant_memberships", "users"],
            TableNames(contexts[0]));
        Assert.Equal(["tenants"], TableNames(contexts[1]));
        Assert.Empty(contexts[2].Model.GetEntityTypes());
        Assert.Empty(contexts[3].Model.GetEntityTypes());
        Assert.Empty(contexts[4].Model.GetEntityTypes());
        Assert.Empty(contexts[5].Model.GetEntityTypes());
        Assert.Equal(
            ["audit_logs", "plans", "tenant_subscriptions"],
            TableNames(contexts[6]));
    }

    [Fact]
    public async Task Public_schema_contains_only_approved_tables()
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await using var command = new NpgsqlCommand(
            "SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE' ORDER BY table_name",
            connection);

        var tables = new List<string>();
        await using (var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken))
        {
            while (await reader.ReadAsync(TestContext.Current.CancellationToken))
            {
                tables.Add(reader.GetString(0));
            }
        }

        _ = Convert.ToInt64(tables.Count, CultureInfo.InvariantCulture);
        Assert.Equal(
            [
                "__EFMigrationsHistory", "audit_logs", "plans", "refresh_tokens",
                "tenant_memberships", "tenant_subscriptions", "tenants", "users",
            ],
            tables);
    }

    private static List<string> TableNames(DbContext context) =>
        [.. context.Model.GetEntityTypes()
            .Select(entity => entity.GetTableName()!)
            .Order(StringComparer.Ordinal)];
}
