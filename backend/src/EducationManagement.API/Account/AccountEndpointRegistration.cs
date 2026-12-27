using EducationManagement.API.Security;
using Microsoft.AspNetCore.Builder;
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
            .WithName("UpdateContactDetails");

        return endpoints;
    }
}
