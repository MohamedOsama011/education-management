using Microsoft.AspNetCore.Http;

namespace EducationManagement.BuildingBlocks.Errors;

/// <summary>
/// Stable machine-readable error codes for authentication and account flows.
/// </summary>
public static class AuthErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";

    public const string IdentifierConflict = "IDENTIFIER_CONFLICT";

    public const string CurrentPasswordInvalid = "CURRENT_PASSWORD_INVALID";

    public const string PasswordPolicyViolation = "PASSWORD_POLICY_VIOLATION";

    public const string AuthenticationRequired = "AUTHENTICATION_REQUIRED";

    public const string InvalidCredentials = "INVALID_CREDENTIALS";

    public const string RefreshTokenInvalid = "REFRESH_TOKEN_INVALID";

    public const string RefreshTokenReused = "REFRESH_TOKEN_REUSED";

    public const string TenantAccessDenied = "TENANT_ACCESS_DENIED";

    public const string CsrfValidationFailed = "CSRF_VALIDATION_FAILED";

    public const string RateLimitExceeded = "RATE_LIMIT_EXCEEDED";

    public const string ResourceNotFound = "RESOURCE_NOT_FOUND";

    public const string InternalError = "INTERNAL_ERROR";

    /// <summary>Gets all defined public auth/account and fallback error codes.</summary>
    public static IReadOnlySet<string> All { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        ValidationFailed,
        IdentifierConflict,
        CurrentPasswordInvalid,
        PasswordPolicyViolation,
        AuthenticationRequired,
        InvalidCredentials,
        RefreshTokenInvalid,
        RefreshTokenReused,
        TenantAccessDenied,
        CsrfValidationFailed,
        RateLimitExceeded,
        ResourceNotFound,
    };
}

/// <summary>
/// Safe, status-mapped error metadata for an approved auth/account error code.
/// </summary>
public sealed record AuthErrorDefinition(int StatusCode, string Title, string Detail);

/// <summary>
/// Maps stable auth/account error codes to HTTP statuses and safe, non-enumerating messages.
/// </summary>
public static class AuthErrorCatalog
{
    private static readonly IReadOnlyDictionary<string, AuthErrorDefinition> Definitions =
        new Dictionary<string, AuthErrorDefinition>(StringComparer.Ordinal)
        {
            [AuthErrorCodes.ValidationFailed] = new(
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "The request contains missing or invalid fields."),
            [AuthErrorCodes.IdentifierConflict] = new(
                StatusCodes.Status409Conflict,
                "Identifier unavailable",
                "The supplied account identifier is not available."),
            [AuthErrorCodes.CurrentPasswordInvalid] = new(
                StatusCodes.Status400BadRequest,
                "Current password is invalid",
                "The current password could not be verified."),
            [AuthErrorCodes.PasswordPolicyViolation] = new(
                StatusCodes.Status400BadRequest,
                "Password policy violation",
                "The supplied password does not meet the password policy."),
            [AuthErrorCodes.AuthenticationRequired] = new(
                StatusCodes.Status401Unauthorized,
                "Authentication required",
                "A valid access token is required."),
            [AuthErrorCodes.InvalidCredentials] = new(
                StatusCodes.Status401Unauthorized,
                "Invalid credentials",
                "The supplied credentials could not be authenticated."),
            [AuthErrorCodes.RefreshTokenInvalid] = new(
                StatusCodes.Status401Unauthorized,
                "Refresh token is invalid",
                "The session could not be refreshed."),
            [AuthErrorCodes.RefreshTokenReused] = new(
                StatusCodes.Status401Unauthorized,
                "Refresh token was reused",
                "The session has been revoked."),
            [AuthErrorCodes.TenantAccessDenied] = new(
                StatusCodes.Status403Forbidden,
                "Tenant access denied",
                "Access to the requested workspace is not permitted."),
            [AuthErrorCodes.CsrfValidationFailed] = new(
                StatusCodes.Status403Forbidden,
                "CSRF validation failed",
                "The request could not be verified."),
            [AuthErrorCodes.RateLimitExceeded] = new(
                StatusCodes.Status429TooManyRequests,
                "Too many requests",
                "Too many requests were received. Try again later."),
            [AuthErrorCodes.ResourceNotFound] = new(
                StatusCodes.Status404NotFound,
                "Resource not found",
                "The requested resource does not exist."),
        };

    /// <summary>Gets whether a code belongs to the approved auth/account catalog.</summary>
    public static bool IsAuthCode(string code) => Definitions.ContainsKey(code);

    /// <summary>Gets safe metadata for an approved auth/account code.</summary>
    public static AuthErrorDefinition DefinitionFor(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return Definitions.TryGetValue(code, out var definition)
            ? definition
            : throw new ArgumentOutOfRangeException(nameof(code), code, "Unknown auth error code.");
    }
}

/// <summary>
/// A safe, expected failure that maps to a stable auth/account ProblemDetails response.
/// Generic exception text is never exposed by the handler.
/// </summary>
public sealed class AuthProblemException : Exception
{
    public AuthProblemException(string code, string? safeDetail = null)
        : base($"Auth problem: {code}")
    {
        Code = code;
        SafeDetail = safeDetail;
    }

    public string Code { get; }

    public string? SafeDetail { get; }
}
