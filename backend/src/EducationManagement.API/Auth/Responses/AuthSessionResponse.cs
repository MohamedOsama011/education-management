namespace EducationManagement.API.Auth.Responses;

/// <summary>Login/refresh success envelope: access token + CSRF token + safe identity summary.</summary>
public sealed record AuthSessionResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string CsrfToken,
    UserSummaryResponse User,
    TenantSummaryResponse Tenant,
    MembershipSummaryResponse Membership);

/// <summary>Safe user summary returned by auth endpoints.</summary>
public sealed record UserSummaryResponse(Guid Id, string? Email, string? Phone);

/// <summary>Safe tenant summary returned by auth endpoints.</summary>
public sealed record TenantSummaryResponse(
    Guid Id,
    string Name,
    string AccessState,
    string TimeZoneId,
    int DefaultLateGraceMinutes);

/// <summary>Safe membership summary returned by auth endpoints.</summary>
public sealed record MembershipSummaryResponse(
    Guid Id,
    string MembershipType,
    string Status,
    DateTimeOffset? JoinedAtUtc);
