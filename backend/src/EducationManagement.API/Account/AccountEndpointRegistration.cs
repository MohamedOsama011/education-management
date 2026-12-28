using EducationManagement.API.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace EducationManagement.API.Account;

/// <summary>Maps account endpoints under <c>/api/v1/account</c>.</summary>
public static class AccountEndpointRegistration
{
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var account = endpoints.MapGroup("/api/v1/account");
        account.MapPatch("/contact-details", ContactDetailsEndpoints.HandleAsync)
            .RequireRateLimiting(RateLimitingConfiguration.AuthSensitivePolicy)
            .Produces<ContactDetailsEndpoints.ContactDetailsResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
            .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status429TooManyRequests)
            .WithName("UpdateContactDetails");

        return endpoints;
    }
}
