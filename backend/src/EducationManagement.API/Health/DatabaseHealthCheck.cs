using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace EducationManagement.API.Health;

/// <summary>
/// Readiness probe for PostgreSQL. It runs a trivial query through the application's configured
/// data source and reports only healthy/unhealthy, never the failure cause.
/// </summary>
public sealed class DatabaseHealthCheck(NpgsqlDataSource dataSource) : IHealthCheck
{
    public static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(5);

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(ProbeTimeout);

        try
        {
            await using var command = dataSource.CreateCommand("SELECT 1");
            command.CommandTimeout = (int)ProbeTimeout.TotalSeconds;

            await command.ExecuteScalarAsync(timeoutSource.Token).ConfigureAwait(false);
            return HealthCheckResult.Healthy();
        }
        catch (Exception)
        {
            return HealthCheckResult.Unhealthy();
        }
    }
}
