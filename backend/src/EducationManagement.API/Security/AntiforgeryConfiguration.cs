using EducationManagement.BuildingBlocks.Errors;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace EducationManagement.API.Security;

/// <summary>
/// ASP.NET Core antiforgery configuration: HttpOnly cookie, Secure outside Development,
/// SameSite from deployment settings, Path=/api/v1/auth. Request tokens travel in JSON and are
/// echoed back as <c>X-CSRF-TOKEN</c> on cookie-authenticated mutations.
/// </summary>
public static class AntiforgeryConfiguration
{
    public static IServiceCollection AddAuthAntiforgery(this IServiceCollection services, AuthSecurityOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);

        var cookies = options.Cookies;
        services.AddAntiforgery(antiforgery =>
        {
            antiforgery.Cookie.Name = cookies.AntiforgeryCookieName;
            antiforgery.Cookie.HttpOnly = true;
            antiforgery.Cookie.SecurePolicy = cookies.Secure
                ? CookieSecurePolicy.Always
                : CookieSecurePolicy.SameAsRequest;
            antiforgery.Cookie.SameSite = cookies.SameSite;
            antiforgery.Cookie.Path = cookies.Path;
            antiforgery.Cookie.Domain = null;
            antiforgery.HeaderName = options.Antiforgery.HeaderName;
        });

        return services;
    }

    /// <summary>
    /// Validates the antiforgery pair; failures map to 403 with zero state change. Validation is
    /// always performed as the anonymous principal: tokens are issued at login (unauthenticated)
    /// and must remain valid on cookie-authenticated refresh/logout even when the SPA also sends
    /// its in-memory Authorization header.
    /// </summary>
    public static async Task ValidateAsync(HttpContext httpContext, IAntiforgery antiforgery)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(antiforgery);

        var originalUser = httpContext.User;
        httpContext.User = AnonymousUser();
        try
        {
            await antiforgery.ValidateRequestAsync(httpContext).ConfigureAwait(false);
        }
        catch (AntiforgeryValidationException)
        {
            throw new AuthProblemException(AuthErrorCodes.CsrfValidationFailed);
        }
        finally
        {
            httpContext.User = originalUser;
        }
    }

    /// <summary>Issues/refreshes the antiforgery cookie and returns the request token (anonymous-bound).</summary>
    public static string IssueRequestToken(HttpContext httpContext, IAntiforgery antiforgery)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(antiforgery);

        var originalUser = httpContext.User;
        httpContext.User = AnonymousUser();
        try
        {
            var tokens = antiforgery.GetAndStoreTokens(httpContext);
            return tokens.RequestToken ?? string.Empty;
        }
        finally
        {
            httpContext.User = originalUser;
        }
    }

    private static System.Security.Claims.ClaimsPrincipal AnonymousUser() =>
        new(new System.Security.Claims.ClaimsIdentity());
}
