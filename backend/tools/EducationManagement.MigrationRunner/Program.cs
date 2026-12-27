namespace EducationManagement.MigrationRunner;

/// <summary>
/// Deployment-time migration runner entry point (<c>DEF-15</c> / <c>DEF-T13</c>). Invoked by the
/// deployment pipeline/CI, never by the API host. Reads the target database from
/// <c>ConnectionStrings__Default</c> (or the <c>MIGRATION_CONNECTION_STRING</c> override) and the
/// optional approved plan code/name from <c>MIGRATION_PLAN_CODE</c> / <c>MIGRATION_PLAN_NAME</c>.
/// No secret is printed.
/// </summary>
public static class Program
{
    public static async Task<int> Main()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("MIGRATION_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__Default");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine(
                "Migration runner needs a database connection string. Set ConnectionStrings__Default " +
                "(or MIGRATION_CONNECTION_STRING). The value is never printed.");
            return 1;
        }

        var planCode = Environment.GetEnvironmentVariable("MIGRATION_PLAN_CODE");
        var planName = Environment.GetEnvironmentVariable("MIGRATION_PLAN_NAME");

        try
        {
            await MigrationRunnerService.ApplyAsync(connectionString, planCode, planName).ConfigureAwait(false);
            Console.WriteLine("Migrations applied in staged order. Deployment-time runner complete.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Migration run failed: {exception.GetType().Name}: {exception.Message}");
            return 1;
        }
    }
}
