namespace EducationManagement.ArchitectureTests.Infrastructure;

/// <summary>Locates repository folders from the test output directory.</summary>
internal static class RepositoryPaths
{
    internal static string BackendRoot { get; } = FindBackendRoot();

    internal static string SourceRoot => Path.Combine(BackendRoot, "src");

    private static string FindBackendRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "EducationManagement.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            $"Could not locate the backend root (EducationManagement.sln) above '{AppContext.BaseDirectory}'.");
    }
}
