using EducationManagement.API.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;

namespace EducationManagement.API.Auth;

/// <summary><c>GET /api/v1/auth/csrf</c>: issues only the antiforgery pair (no credential).</summary>
public static class CsrfEndpoints
{
    public sealed record CsrfResponse(string CsrfToken);

    public static IResult Handle(HttpContext httpContext, IAntiforgery antiforgery)
    {
        var token = AntiforgeryConfiguration.IssueRequestToken(httpContext, antiforgery);
        return Results.Ok(new CsrfResponse(token));
    }
}
