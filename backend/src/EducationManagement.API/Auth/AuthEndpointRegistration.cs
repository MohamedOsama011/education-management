using EducationManagement.API.Account;
using EducationManagement.API.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EducationManagement.API.Auth;

/// <summary>Maps all Sprint 2 auth endpoints under <c>/api/v1/auth</c> with rate-limit policies.</summary>
public static class AuthEndpointRegistration
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var auth = endpoints.MapGroup("/api/v1/auth");

        auth.MapPost("/register", RegistrationEndpoints.HandleAsync)
            .RequireRateLimiting(RateLimitingConfiguration.RegisterPolicy)
            .WithName("RegisterTeacher");

        auth.MapPost("/login", LoginEndpoints.HandleAsync)
            .RequireRateLimiting(RateLimitingConfiguration.LoginPolicy)
            .WithName("TeacherLogin");

        auth.MapGet("/csrf", CsrfEndpoints.Handle)
            .RequireRateLimiting(RateLimitingConfiguration.CsrfPolicy)
            .WithName("IssueCsrfToken");

        auth.MapPost("/refresh", RefreshEndpoints.HandleAsync)
            .RequireRateLimiting(RateLimitingConfiguration.AuthCookiePolicy)
            .WithName("RefreshSession");

        auth.MapPost("/logout", LogoutEndpoints.HandleAsync)
            .RequireRateLimiting(RateLimitingConfiguration.AuthCookiePolicy)
            .WithName("TeacherLogout");

        auth.MapGet("/session", SessionEndpoints.Handle)
            .WithName("GetSession");

        auth.MapPost("/password/change", PasswordEndpoints.HandleAsync)
            .RequireRateLimiting(RateLimitingConfiguration.AuthSensitivePolicy)
            .WithName("ChangePassword");

        return endpoints;
    }
}
