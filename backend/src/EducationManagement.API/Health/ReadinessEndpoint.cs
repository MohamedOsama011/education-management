using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EducationManagement.API.Health;

/// <summary>
/// Readiness probe. It runs the PostgreSQL check within the five-second budget and reports
/// <c>503</c> without disclosing the failure cause.
/// </summary>
public static class ReadinessEndpoint
{
    public const string Pattern = "/health/ready";

    public const string ReadinessTag = "ready";

    public static IEndpointConventionBuilder MapReadiness(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        return endpoints.MapHealthChecks(Pattern, new HealthCheckOptions
        {
            Predicate = static registration => registration.Tags.Contains(ReadinessTag),
            ResponseWriter = HealthResponseWriter.WriteAsync,
            ResultStatusCodes =
            {
                [HealthStatus.Healthy] = StatusCodes.Status200OK,
                [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable,
                [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable,
            },
        });
    }
}
