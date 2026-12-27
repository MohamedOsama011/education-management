namespace EducationManagement.API.Auth.Responses;

/// <summary>Protected session response built only from the server-resolved Tenant context.</summary>
public sealed record SessionResponse(
    UserSummaryResponse User,
    TenantSummaryResponse Tenant,
    MembershipSummaryResponse Membership);
