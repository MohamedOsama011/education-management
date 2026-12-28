using Microsoft.AspNetCore.Http;

namespace EducationManagement.API.Security;

/// <summary>
/// Writes/clears the <c>em_refresh</c> cookie with the contracted attributes (HttpOnly, Secure
/// outside Development, SameSite from deployment settings, Path=/api/v1/auth, no Domain).
/// The raw refresh token is placed only here — never in bodies, URLs, or logs.
/// </summary>
public static class AuthCookieWriter
{
    public static void WriteRefreshCookie(HttpContext httpContext, string rawToken, AuthSecurityOptions options)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);
        ArgumentNullException.ThrowIfNull(options);

        httpContext.Response.Cookies.Append(
            options.Cookies.RefreshCookieName,
            rawToken,
            BuildOptions(options, expires: DateTimeOffset.UtcNow.AddDays(options.RefreshToken.LifetimeDays)));
    }

    public static void ClearRefreshCookie(HttpContext httpContext, AuthSecurityOptions options)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(options);

        httpContext.Response.Cookies.Append(
            options.Cookies.RefreshCookieName,
            string.Empty,
            BuildOptions(options, expires: DateTimeOffset.UnixEpoch));
    }

    public static string? ReadRefreshToken(HttpContext httpContext, AuthSecurityOptions options)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(options);

        return httpContext.Request.Cookies.TryGetValue(options.Cookies.RefreshCookieName, out var value)
            && !string.IsNullOrWhiteSpace(value)
                ? value
                : null;
    }

    private static CookieOptions BuildOptions(AuthSecurityOptions options, DateTimeOffset expires) => new()
    {
        HttpOnly = true,
        Secure = options.Cookies.Secure,
        SameSite = options.Cookies.SameSite,
        Path = options.Cookies.Path,
        Domain = null,
        Expires = expires,
        IsEssential = true,
    };
}
