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
/// Proves the persistence foundation: every module context resolves, defines no entity, and the
/// database still contains zero application tables (SC-005, SC-009).
/// </summary>
[Trait("Category", "Integration")]
public sealed class DbContextRegistrationTests
{
    [Fact]
    public void Every_module_context_resolves_and_declares_no_entity()
    {
        using var factory = new ApiFactory(TestDatabase.ConnectionString);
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

        foreach (var context in contexts)
        {
            Assert.Empty(context.Model.GetEntityTypes());
        }
    }

    [Fact]
    public async Task Public_schema_contains_no_application_tables()
    {
        await using var connection = new NpgsqlConnection(TestDatabase.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await using var command = new NpgsqlCommand(
            "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE'",
            connection);

        var count = Convert.ToInt64(
            await command.ExecuteScalarAsync(TestContext.Current.CancellationToken),
            CultureInfo.InvariantCulture);

        Assert.Equal(0, count);
    }
}

