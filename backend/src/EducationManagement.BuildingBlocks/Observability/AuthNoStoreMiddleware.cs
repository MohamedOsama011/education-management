using Microsoft.AspNetCore.Http;

namespace EducationManagement.BuildingBlocks.Observability;

/// <summary>
/// Ensures authentication and account responses are never stored by intermediaries or browsers.
/// </summary>
public sealed class AuthNoStoreMiddleware(RequestDelegate next)
{
    private static readonly PathString[] ProtectedPrefixes =
    [
        new("/api/v1/auth"),
        new("/api/v1/account"),
    ];

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (AppliesTo(context.Request.Path))
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return Task.CompletedTask;
            });
        }

        await next(context).ConfigureAwait(false);
    }

    public static bool AppliesTo(PathString path) =>
        ProtectedPrefixes.Any(prefix => path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase));
}
