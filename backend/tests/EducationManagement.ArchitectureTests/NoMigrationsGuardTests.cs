using EducationManagement.ArchitectureTests.Infrastructure;
using Xunit;

namespace EducationManagement.ArchitectureTests;

/// <summary>
/// Guards the deferred migration decision (<c>DEF-T13</c> / <c>DEF-15</c>). While unresolved,
/// no migration folder, model set, or schema-creation call may appear in the source tree.
/// </summary>
public sealed class NoMigrationsGuardTests
{
    private static readonly string[] ForbiddenSourcePatterns =
    [
        "DbSet<",
        "EnsureCreated(",
        "Database.Migrate(",
    ];

    [Fact]
    public void No_migration_folder_exists()
    {
        var migrationFolders = Directory
            .EnumerateDirectories(RepositoryPaths.SourceRoot, "*", SearchOption.AllDirectories)
            .Where(directory => string.Equals(Path.GetFileName(directory), "Migrations", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Assert.Empty(migrationFolders);
    }

    [Fact]
    public void No_schema_creation_or_model_set_usage_exists()
    {
        var violations = new List<string>();

        foreach (var file in SourceFiles())
        {
            var content = File.ReadAllText(file);
            foreach (var pattern in ForbiddenSourcePatterns)
            {
                if (content.Contains(pattern, StringComparison.Ordinal))
                {
                    violations.Add($"{Path.GetRelativePath(RepositoryPaths.BackendRoot, file)} contains '{pattern}'.");
                }
            }
        }

        Assert.Empty(violations);
    }

    private static IEnumerable<string> SourceFiles() =>
        Directory.EnumerateFiles(RepositoryPaths.SourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));
}
