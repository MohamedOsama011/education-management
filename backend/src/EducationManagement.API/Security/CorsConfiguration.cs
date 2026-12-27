using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EducationManagement.API.Security;

/// <summary>Strict exact-origin CORS policy (no wildcard, no reflection, credentials allow-listed).</summary>
public static class CorsConfiguration
{
    public const string PolicyName = "StrictAuthCors";

    public static IServiceCollection AddStrictCors(this IServiceCollection services, AuthSecurityOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);

        services.AddCors(cors =>
        {
            cors.AddPolicy(PolicyName, policy =>
            {
                policy.WithOrigins(options.CorsAllowedOrigins.ToArray())
                    .AllowCredentials()
                    .WithMethods("GET", "POST", "PATCH")
                    .WithHeaders("Authorization", "Content-Type", "X-CSRF-TOKEN", "X-Correlation-ID")
                    .WithExposedHeaders("X-Correlation-ID")
                    .SetPreflightMaxAge(TimeSpan.FromSeconds(options.CorsPreflightMaxAgeSeconds));
            });
        });

        return services;
    }
}
