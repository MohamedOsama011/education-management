using System.Security.Claims;
using EducationManagement.BuildingBlocks.Errors;
using Microsoft.AspNetCore.Http;

namespace EducationManagement.API.Security;

/// <summary>
/// Requires a valid access token plus a server-resolved active Tenant context for protected
/// auth/account routes. Missing/invalid token maps to <c>401 AUTHENTICATION_REQUIRED</c>;
/// authenticated-but-ineligible maps to <c>403 TENANT_ACCESS_DENIED</c> before any handler runs.
/// Client-supplied TenantId values are ignored (never read here).
/// </summary>
public sealed class TenantContextMiddleware(RequestDelegate next)
{
    public const string SessionPath = "/api/v1/auth/session";

    public const string PasswordChangePath = "/api/v1/auth/password/change";

    public const string ContactDetailsPath = "/api/v1/account/contact-details";

    private static readonly string[] ProtectedPaths = [SessionPath, PasswordChangePath, ContactDetailsPath];

    public async Task InvokeAsync(HttpContext httpContext, TenantContextResolver resolver)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(resolver);

        if (!IsProtected(httpContext.Request.Path))
        {
            await next(httpContext).ConfigureAwait(false);
            return;
        }

        var userId = ResolveUserId(httpContext);
        if (userId is null)
        {
            throw new AuthProblemException(AuthErrorCodes.AuthenticationRequired);
        }

        var context = await resolver.ResolveAsync(userId.Value, httpContext.RequestAborted).ConfigureAwait(false);
        if (context is null)
        {
            throw new AuthProblemException(AuthErrorCodes.TenantAccessDenied);
        }

        httpContext.Items[TenantContext.ItemKey] = context;
        await next(httpContext).ConfigureAwait(false);
    }

    public static bool IsProtected(PathString path)
    {
        // Routing tolerates a trailing slash; normalize it so protected-route matching (and the
        // resulting 401 vs 403 mapping) is identical for `/session` and `/session/`.
        var raw = path.Value ?? string.Empty;
        var normalized = raw.Length > 1 && raw.EndsWith('/') ? raw.TrimEnd('/') : raw;
        return ProtectedPaths.Any(candidate =>
            string.Equals(normalized, candidate, StringComparison.OrdinalIgnoreCase));
    }

    private static Guid? ResolveUserId(HttpContext httpContext)
    {
        var subject = httpContext.User.FindFirst(JwtSubjectClaim)?.Value
            ?? httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(subject, out var userId) ? userId : null;
    }

    private const string JwtSubjectClaim = "sub";
}
