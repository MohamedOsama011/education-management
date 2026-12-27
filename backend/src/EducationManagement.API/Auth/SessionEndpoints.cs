using EducationManagement.API.Auth.Responses;
using EducationManagement.API.Security;
using Microsoft.AspNetCore.Http;

namespace EducationManagement.API.Auth;

/// <summary><c>GET /api/v1/auth/session</c>: only the server-resolved safe Tenant context.</summary>
public static class SessionEndpoints
{
    public static IResult Handle(HttpContext httpContext)
    {
        var context = TenantContext.Require(httpContext);
        return Results.Ok(new SessionResponse(
            new UserSummaryResponse(context.User.Id, context.User.Email, context.User.Phone),
            new TenantSummaryResponse(
                context.Tenant.Id, context.Tenant.Name, context.Tenant.AccessState,
                context.Tenant.TimeZoneId, context.Tenant.DefaultLateGraceMinutes),
            new MembershipSummaryResponse(
                context.Membership.Id, context.Membership.MembershipType, context.Membership.Status, context.Membership.JoinedAtUtc)));
    }
}
