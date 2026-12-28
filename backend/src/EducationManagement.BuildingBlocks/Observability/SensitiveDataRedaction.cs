using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace EducationManagement.BuildingBlocks.Observability;

/// <summary>
/// Redaction helpers used before any value reaches logs or audit JSON. Secrets, credentials,
/// tokens, cookies, CSRF values, connection strings, request/response bodies, and unnecessary
/// PII are replaced instead of logged.
/// </summary>
public static partial class SensitiveDataRedaction
{
    public const string RedactedValue = "[REDACTED]";

    private static readonly HashSet<string> SensitiveKeyFragments = new(StringComparer.OrdinalIgnoreCase)
    {
        "password",
        "hash",
        "token",
        "cookie",
        "csrf",
        "secret",
        "authorization",
        "connectionstring",
        "connection_string",
        "body",
        "email",
        "phone",
        "identifier",
    };

    private static readonly HashSet<string> SensitiveHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization",
        "Proxy-Authorization",
        "Cookie",
        "Set-Cookie",
        "X-CSRF-TOKEN",
    };

    public static bool IsSensitiveKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (string.Equals(key, "X-Correlation-ID", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return SensitiveKeyFragments.Any(fragment => key.Contains(fragment, StringComparison.OrdinalIgnoreCase));
    }

    public static string RedactValue(string key, string? value) =>
        value is null || string.IsNullOrEmpty(value) || IsSensitiveKey(key) ? RedactedValue : value;

    public static string RedactHeader(string name, string? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (SensitiveHeaders.Contains(name) || IsSensitiveKey(name))
        {
            return RedactedValue;
        }

        return string.IsNullOrEmpty(value) ? RedactedValue : value;
    }

    public static string RedactEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return RedactedValue;
        }

        var atIndex = email.IndexOf('@', StringComparison.Ordinal);
        return atIndex <= 0 ? RedactedValue : $"{email[0]}***@{email[(atIndex + 1)..]}";
    }

    public static string RedactPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return RedactedValue;
        }

        var trimmed = phone.Trim();
        return trimmed.Length <= 4 ? RedactedValue : $"***{trimmed[^4..]}";
    }

    public static string RedactBearerToken(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return RedactedValue;
        }

        return RedactedValue;
    }

    /// <summary>
    /// Replaces sensitive values inside a free-form message with the redaction marker. Only
    /// short, non-secret context may remain; callers should still avoid logging bodies.
    /// </summary>
    public static string RedactFreeText(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var redacted = BearerPattern().Replace(text, $"Bearer {RedactedValue}");
        redacted = ConnectionStringPattern().Replace(redacted, $"{RedactedValue} (connection string)");
        return redacted;
    }

    /// <summary>
    /// Parses JSON and replaces values whose property names identify secrets, credentials,
    /// tokens, cookies, connection strings, bodies, or unnecessary PII.
    /// </summary>
    public static string? SanitizeJson(string? json)
    {
        if (json is null)
        {
            return null;
        }

        JsonNode? node;
        try
        {
            node = JsonNode.Parse(json);
        }
        catch (JsonException exception)
        {
            throw new ArgumentException("Audit JSON payload is not valid JSON.", nameof(json), exception);
        }

        SanitizeNode(node);
        return node?.ToJsonString() ?? "null";
    }

    private static void SanitizeNode(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject jsonObject:
                foreach (var property in jsonObject.ToArray())
                {
                    if (property.Key is not null)
                    {
                        var sensitive = IsSensitiveKey(property.Key);
                        if (sensitive && property.Value is not null)
                        {
                            jsonObject[property.Key] = JsonValue.Create(RedactedValue);
                        }
                        else
                        {
                            SanitizeNode(property.Value);
                        }
                    }
                }

                break;
            case JsonArray jsonArray:
                foreach (var item in jsonArray)
                {
                    SanitizeNode(item);
                }

                break;
        }
    }

    [GeneratedRegex(@"Bearer\s+[A-Za-z0-9._~+/=-]+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex BearerPattern();

    [GeneratedRegex(
        @"(?:Host|Server)\s*=\s*[^;\r\n]+(?:;[^\r\n]*)?(?:Password|Pwd)\s*=\s*[^;\r\n]+(?:;[^\r\n]*)?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex ConnectionStringPattern();
}
