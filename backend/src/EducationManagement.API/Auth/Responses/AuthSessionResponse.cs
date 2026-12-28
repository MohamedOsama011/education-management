namespace EducationManagement.API.Auth.Responses;

/// <summary>Login/refresh success envelope: access token + CSRF token + safe identity summary.</summary>
public sealed record AuthSessionResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string CsrfToken,
    UserSummaryResponse User,
    LoginTenantResponse Tenant,
    LoginMembershipResponse Membership);

/// <summary>
/// Login tenant summary per auth-api §2 (no <c>defaultLateGraceMinutes</c>; that field belongs
/// only to the register and session contracts).
/// </summary>
public sealed record LoginTenantResponse(Guid Id, string Name, string AccessState, string TimeZoneId);

/// <summary>
/// Login membership summary per auth-api §2 (no <c>joinedAtUtc</c>; that field belongs only to
/// the register and session contracts).
/// </summary>
public sealed record LoginMembershipResponse(Guid Id, string MembershipType, string Status);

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
