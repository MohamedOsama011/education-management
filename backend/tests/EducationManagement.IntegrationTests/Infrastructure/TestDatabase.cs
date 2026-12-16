using Npgsql;

namespace EducationManagement.IntegrationTests.Infrastructure;

/// <summary>
/// Resolves the test database configuration. Integration tests never fall back to the
/// application database and never contain a credential.
/// </summary>
public static class TestDatabase
{
    private const string EnvironmentVariable = "ConnectionStrings__Test";

    public static string ConnectionString =>
        Environment.GetEnvironmentVariable(EnvironmentVariable)
        ?? throw new InvalidOperationException(
            $"Integration tests need a PostgreSQL test database. Set the '{EnvironmentVariable}' environment variable "
            + "(for example Host=localhost;Port=5432;Database=education_management_test;Username=education;Password=...). "
            + "The value is never logged.");

    public static string UnreachableConnectionString
    {
        get
        {
            var builder = new NpgsqlConnectionStringBuilder(ConnectionString)
            {
                Port = 1,
                Timeout = 1,
                CommandTimeout = 1,
            };

            return builder.ConnectionString;
        }
    }
}
