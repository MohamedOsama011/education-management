using EducationManagement.API.Account;
using EducationManagement.API.Auth.Responses;
using EducationManagement.API.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace EducationManagement.API.Auth;

/// <summary>
/// Maps all Sprint 2 auth endpoints under <c>/api/v1/auth</c> with rate-limit policies and
/// OpenAPI response metadata (success DTOs plus stable ProblemDetails error codes).
/// </summary>
public static class AuthEndpointRegistration
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var auth = endpoints.MapGroup("/api/v1/auth");

        auth.MapPost("/register", RegistrationEndpoints.HandleAsync)
            .RequireRateLimiting(RateLimitingConfiguration.RegisterPolicy)
            .Produces<RegistrationEndpoints.RegisterResponse>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status429TooManyRequests)
            .WithName("RegisterTeacher");

        auth.MapPost("/login", LoginEndpoints.HandleAsync)
            .RequireRateLimiting(RateLimitingConfiguration.LoginPolicy)
            .Produces<AuthSessionResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
            .Produces<ProblemDetails>(StatusCodes.Status429TooManyRequests)
            .WithName("TeacherLogin");

        auth.MapGet("/csrf", CsrfEndpoints.Handle)
            .RequireRateLimiting(RateLimitingConfiguration.CsrfPolicy)
            .Produces<CsrfEndpoints.CsrfResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status429TooManyRequests)
            .WithName("IssueCsrfToken");

        auth.MapPost("/refresh", RefreshEndpoints.HandleAsync)
            .RequireRateLimiting(RateLimitingConfiguration.AuthCookiePolicy)
            .Produces<RefreshEndpoints.RefreshResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
            .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
            .Produces<ProblemDetails>(StatusCodes.Status429TooManyRequests)
            .WithName("RefreshSession");

        auth.MapPost("/logout", LogoutEndpoints.HandleAsync)
            .RequireRateLimiting(RateLimitingConfiguration.AuthCookiePolicy)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
            .Produces<ProblemDetails>(StatusCodes.Status429TooManyRequests)
            .WithName("TeacherLogout");

        auth.MapGet("/session", SessionEndpoints.Handle)
            .Produces<SessionResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
            .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
            .WithName("GetSession");

        auth.MapPost("/password/change", PasswordEndpoints.HandleAsync)
            .RequireRateLimiting(RateLimitingConfiguration.AuthSensitivePolicy)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
            .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
            .Produces<ProblemDetails>(StatusCodes.Status429TooManyRequests)
            .WithName("ChangePassword");

        return endpoints;
    }
}
