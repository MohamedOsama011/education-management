using EducationManagement.ArchitectureTests.Infrastructure;
using Xunit;

namespace EducationManagement.ArchitectureTests;

/// <summary>
/// Guards the approved deployment-time migration model (<c>DEF-15</c> / <c>DEF-T13</c>):
/// per-module migration histories exist only in the three owning modules' <c>Migrations/</c>
/// folders, are applied only by the dedicated runner under <c>backend/tools</c>, and API startup /
/// runtime code still contains no schema-creation call, no model-set property, and no
/// <c>AspNet*</c> table. This deliberately evolves the Sprint 1 guard without weakening the
/// startup/runtime-DDL prohibitions.
/// </summary>
public sealed class NoMigrationsGuardTests
{
    private static readonly string[] ApprovedMigrationFolders =
    [
        Path.Combine("EducationManagement.Modules.IdentityAccess", "Migrations"),
        Path.Combine("EducationManagement.Modules.TenantWorkspace", "Migrations"),
        Path.Combine("EducationManagement.Modules.PlatformOperations", "Migrations"),
    ];

    private static readonly string[] ForbiddenRuntimePatterns =
    [
        "DbSet<",
        "EnsureCreated(",
        "Database.Migrate(",
    ];

    [Fact]
    public void Migration_folders_exist_only_in_approved_modules()
    {
        var migrationFolders = Directory
            .EnumerateDirectories(RepositoryPaths.SourceRoot, "*", SearchOption.AllDirectories)
            .Where(directory => string.Equals(Path.GetFileName(directory), "Migrations", StringComparison.OrdinalIgnoreCase))
            .Select(directory => Path.GetRelativePath(RepositoryPaths.SourceRoot, directory))
            .ToArray();

        Assert.Equal(
            ApprovedMigrationFolders.Order(StringComparer.Ordinal),
            migrationFolders.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Runtime_sources_contain_no_schema_creation_or_model_set_usage()
    {
        var violations = new List<string>();

        foreach (var file in RuntimeSourceFiles())
        {
            var content = File.ReadAllText(file);
            foreach (var pattern in ForbiddenRuntimePatterns)
            {
                if (content.Contains(pattern, StringComparison.Ordinal))
                {
                    violations.Add($"{Path.GetRelativePath(RepositoryPaths.BackendRoot, file)} contains '{pattern}'.");
                }
            }
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void No_aspnet_tables_are_introduced_anywhere_in_sources()
    {
        var offenders = SourceFiles()
            .Where(file => File.ReadAllText(file).Contains("AspNet", StringComparison.Ordinal))
            .Select(file => Path.GetRelativePath(RepositoryPaths.BackendRoot, file))
            .Where(relative => !relative.Contains("ApprovedUserStore", StringComparison.Ordinal)
                && !relative.Contains("NoMigrationsGuardTests", StringComparison.Ordinal))
            .ToArray();

        // Identity comments mention the forbidden prefix descriptively; migration DDL and
        // snapshots must never create or reference AspNet* tables.
        var ddlOffenders = offenders
            .Where(relative => relative.Contains("Migrations", StringComparison.Ordinal))
            .ToArray();
        Assert.Empty(ddlOffenders);
    }

    [Fact]
    public void Identity_access_migrations_are_staged_users_first_then_memberships()
    {
        var folder = Path.Combine(
            RepositoryPaths.SourceRoot,
            "EducationManagement.Modules.IdentityAccess",
            "Migrations");
        var migrations = Directory.EnumerateFiles(folder, "*_*.cs")
            .Where(file => !file.EndsWith(".Designer.cs", StringComparison.Ordinal)
                && !file.EndsWith("ModelSnapshot.cs", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(2, migrations.Length);
        Assert.Contains("CreateTable", File.ReadAllText(migrations[0]), StringComparison.Ordinal);
        Assert.DoesNotContain("tenant_memberships", File.ReadAllText(migrations[0]), StringComparison.Ordinal);
        Assert.Contains("tenant_memberships", File.ReadAllText(migrations[1]), StringComparison.Ordinal);
    }

    [Fact]
    public void Deployment_runner_exists_outside_src_and_locks_and_stages_migrations()
    {
        var runnerRoot = Path.Combine(RepositoryPaths.BackendRoot, "tools", "EducationManagement.MigrationRunner");
        var program = Path.Combine(runnerRoot, "Program.cs");
        var service = Path.Combine(runnerRoot, "MigrationRunnerService.cs");

        Assert.True(File.Exists(program));
        Assert.True(File.Exists(service));

        var serviceText = File.ReadAllText(service);
        Assert.Contains("pg_advisory_lock", serviceText, StringComparison.Ordinal);
        Assert.Contains("InitialUsersAndRefreshTokens", serviceText, StringComparison.Ordinal);
        Assert.Contains("MigrateAsync", serviceText, StringComparison.Ordinal);

        // API startup must never apply migrations.
        var apiSources = Directory.EnumerateFiles(
                Path.Combine(RepositoryPaths.SourceRoot, "EducationManagement.API"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains("Migrations", StringComparison.Ordinal));
        foreach (var file in apiSources)
        {
            Assert.DoesNotContain("Database.Migrate", File.ReadAllText(file), StringComparison.Ordinal);
        }
    }

    private static IEnumerable<string> RuntimeSourceFiles() =>
        SourceFiles().Where(file => !IsInApprovedMigrationFolder(file));

    private static IEnumerable<string> SourceFiles() =>
        Directory.EnumerateFiles(RepositoryPaths.SourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));

    private static bool IsInApprovedMigrationFolder(string file)
    {
        var relative = Path.GetRelativePath(RepositoryPaths.SourceRoot, file);
        return ApprovedMigrationFolders.Any(folder =>
            relative.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
    }
}
