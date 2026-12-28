namespace EducationManagement.API.Auth.Responses;

/// <summary>Protected session response built only from the server-resolved Tenant context.</summary>
public sealed record SessionResponse(
    UserSummaryResponse User,
    TenantSummaryResponse Tenant,
    SessionMembershipResponse Membership);

/// <summary>
/// Session membership summary per auth-api §6 (no <c>status</c>; that field belongs only to the
/// register contract).
/// </summary>
public sealed record SessionMembershipResponse(Guid Id, string MembershipType, DateTimeOffset? JoinedAtUtc);
