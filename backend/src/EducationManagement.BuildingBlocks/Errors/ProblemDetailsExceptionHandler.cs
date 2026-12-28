using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace EducationManagement.BuildingBlocks.Errors;

/// <summary>
/// Converts expected auth/account failures and unhandled exceptions into the approved
/// problem-details shape. Exception text, stack traces, SQL, and connection data never reach
/// the client.
/// </summary>
public sealed class ProblemDetailsExceptionHandler(ILogger<ProblemDetailsExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is AuthProblemException authException && AuthErrorCatalog.IsAuthCode(authException.Code))
        {
            var definition = AuthErrorCatalog.DefinitionFor(authException.Code);
            var detail = authException.SafeDetail ?? definition.Detail;

            logger.LogWarning(
                "Request rejected with {Code} while processing {Method} {Path}",
                authException.Code,
                httpContext.Request.Method,
                httpContext.Request.Path.Value);

            await WriteProblemAsync(
                httpContext,
                definition.StatusCode,
                authException.Code,
                definition.Title,
                detail,
                cancellationToken).ConfigureAwait(false);
            return true;
        }

        logger.LogError(
            exception,
            "Unhandled exception while processing {Method} {Path}",
            httpContext.Request.Method,
            httpContext.Request.Path.Value);

        await WriteProblemAsync(
            httpContext,
            StatusCodes.Status500InternalServerError,
            AuthErrorCodes.InternalError,
            "An unexpected error occurred.",
            "The request could not be completed.",
            cancellationToken).ConfigureAwait(false);
        return true;
    }

    private static async Task WriteProblemAsync(
        HttpContext httpContext,
        int statusCode,
        string code,
        string title,
        string detail,
        CancellationToken cancellationToken)
    {
        var problem = ApiProblemDetailsFactory.Create(
            httpContext,
            statusCode,
            code,
            title,
            detail);

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.Headers.CacheControl = "no-store";
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken).ConfigureAwait(false);
    }
}
