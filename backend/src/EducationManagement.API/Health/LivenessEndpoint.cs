using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Routing;

namespace EducationManagement.API.Health;

/// <summary>
/// Liveness probe. It checks nothing but the running process, so it stays healthy while the
/// database is unavailable.
/// </summary>
public static class LivenessEndpoint
{
    public const string Pattern = "/health/live";

    public static IEndpointConventionBuilder MapLiveness(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        return endpoints.MapHealthChecks(Pattern, new HealthCheckOptions
        {
            Predicate = static _ => false,
            ResponseWriter = HealthResponseWriter.WriteAsync,
        });
    }
}
