using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;

namespace EducationManagement.BuildingBlocks.Observability;

/// <summary>
/// Accepts, generates, echoes, and logs the <c>X-Correlation-ID</c> request header.
/// An invalid value never rejects the request; a new identifier is generated instead.
/// </summary>
public sealed partial class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-ID";

    public const string ItemKey = "CorrelationId";

    private const string ScopeKey = "CorrelationId";

    [GeneratedRegex("^[A-Za-z0-9._-]{1,64}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ValidCorrelationId();

    public static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value) && ValidCorrelationId().IsMatch(value);

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var correlationId = Resolve(context.Request.Headers[HeaderName]);

        context.TraceIdentifier = correlationId;
        context.Items[ItemKey] = correlationId;
        context.Response.Headers[HeaderName] = correlationId;

        using (logger.BeginScope(new Dictionary<string, object> { [ScopeKey] = correlationId }))
        {
            await next(context).ConfigureAwait(false);
        }
    }

    private static string Resolve(StringValues values)
    {
        if (values.Count == 1 && IsValid(values[0]))
        {
            return values[0]!;
        }

        return Guid.NewGuid().ToString("N");
    }
}
