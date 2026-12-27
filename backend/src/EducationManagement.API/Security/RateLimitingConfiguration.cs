using System.Threading.RateLimiting;
using EducationManagement.BuildingBlocks.Errors;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace EducationManagement.API.Security;

/// <summary>
/// Named built-in rate-limit policies partitioned by connection client IP (untrusted forwarded
/// headers never reset a partition). Rejection returns stable 429 ProblemDetails plus Retry-After.
/// </summary>
public static class RateLimitingConfiguration
{
    public const string RegisterPolicy = "register";

    public const string LoginPolicy = "login";

    public const string AuthCookiePolicy = "auth-cookie";

    public const string AuthSensitivePolicy = "auth-sensitive";

    public const string CsrfPolicy = "csrf";

    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services, AuthSecurityOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);

        services.AddRateLimiter(limiter =>
        {
            limiter.AddPolicy(RegisterPolicy, httpContext => Partition(httpContext, options.RateLimiting.Register));
            limiter.AddPolicy(LoginPolicy, httpContext => Partition(httpContext, options.RateLimiting.Login));
            limiter.AddPolicy(AuthCookiePolicy, httpContext => Partition(httpContext, options.RateLimiting.AuthCookie));
            limiter.AddPolicy(AuthSensitivePolicy, httpContext => Partition(httpContext, options.RateLimiting.AuthSensitive));
            limiter.AddPolicy(CsrfPolicy, httpContext => Partition(httpContext, options.RateLimiting.Csrf));

            limiter.OnRejected = async (context, cancellationToken) =>
            {
                var problem = ApiProblemDetailsFactory.Create(
                    context.HttpContext,
                    StatusCodes.Status429TooManyRequests,
                    AuthErrorCodes.RateLimitExceeded,
                    "Too many requests",
                    "Too many requests were received. Try again later.");

                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
                }

                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                await context.HttpContext.Response.WriteAsJsonAsync(problem, cancellationToken).ConfigureAwait(false);
            };
        });

        return services;
    }

    private static RateLimitPartition<string> Partition(HttpContext httpContext, RateLimitPolicySettings settings)
    {
        var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = settings.PermitLimit,
            Window = settings.Window,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0,
        });
    }
}
