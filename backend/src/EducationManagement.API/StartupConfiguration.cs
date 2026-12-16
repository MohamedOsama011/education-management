using Npgsql;

namespace EducationManagement.API;

/// <summary>
/// Validates required startup configuration. Failures name the missing setting and never echo
/// the configured value, because it may contain a credential.
/// </summary>
public static class StartupConfiguration
{
    public const string ConnectionStringName = "ConnectionStrings:Default";

    public const string EnvironmentVariableName = "ConnectionStrings__Default";

    public static string GetValidatedConnectionString(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var value = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"The database connection string '{ConnectionStringName}' is missing. "
                + $"Set it with the '{EnvironmentVariableName}' environment variable or with user secrets.");
        }

        try
        {
            var builder = new NpgsqlConnectionStringBuilder(value);
            if (string.IsNullOrWhiteSpace(builder.Host) || string.IsNullOrWhiteSpace(builder.Database))
            {
                throw new InvalidOperationException(
                    $"The database connection string '{ConnectionStringName}' must name a host and a database. "
                    + "The configured value is not printed.");
            }
        }
        catch (ArgumentException)
        {
            throw new InvalidOperationException(
                $"The database connection string '{ConnectionStringName}' is not a valid PostgreSQL connection string. "
                + "The configured value is not printed.");
        }

        return value;
    }
}
