using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EducationManagement.BuildingBlocks.Errors;

/// <summary>
/// Builds the RFC 9457 problem-details envelope defined by
/// <c>specs/001-solution-foundation/contracts/api-conventions.md</c>.
/// </summary>
public static class ApiProblemDetailsFactory
{
    private const string TypePrefix = "https://education-management/errors/";

    public static ProblemDetails Create(
        HttpContext context,
        int statusCode,
        string code,
        string title,
        string? detail = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        var problem = new ProblemDetails
        {
            Type = TypePrefix + code.ToLowerInvariant().Replace('_', '-'),
            Title = title,
            Status = statusCode,
            Detail = detail,
            Instance = context.Request.Path,
        };

        problem.Extensions["code"] = code;
        return problem;
    }
}
