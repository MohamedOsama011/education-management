namespace EducationManagement.Modules.IdentityAccess.Contracts;

/// <summary>Command for the credential-verification phase of login.</summary>
public sealed record LoginVerificationCommand(string Identifier, string Password, DateTimeOffset Now);

/// <summary>
/// Verified login principal: credentials checked, User active, active membership resolved.
/// Tenant suspension is checked by the API orchestrator (Tenant Workspace contract) inside the
/// same transaction before any token is issued.
/// </summary>
public sealed record VerifiedLogin(UserSummary User, MembershipSummary Membership);

/// <summary>
/// Verifies identifiers/passwords through ASP.NET Core Identity with a uniform non-enumerating
/// failure (<c>INVALID_CREDENTIALS</c>) for unknown/malformed identifiers and every eligibility
/// failure owned by this module.
/// </summary>
public interface ILoginService
{
    Task<VerifiedLogin> VerifyLoginAsync(LoginVerificationCommand command, CancellationToken cancellationToken = default);
}

/// <summary>Password-change use case (current password required; revokes all refresh tokens).</summary>
public interface IPasswordChangeService
{
    Task ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, DateTimeOffset now, CancellationToken cancellationToken = default);
}

/// <summary>Command for a contact-details change.</summary>
public sealed record ContactChangeCommand(
    Guid UserId,
    string CurrentPassword,
    string? Email,
    string? Phone,
    bool EmailSupplied,
    bool PhoneSupplied,
    DateTimeOffset Now);

/// <summary>Result of a contact-details change (safe summary values only).</summary>
public sealed record ContactChangeResult(string? Email, string? Phone, string? PreviousEmail, string? PreviousPhone);

/// <summary>
/// Contact-details use case: current password required, approved canonicalization/uniqueness,
/// at least one identifier must remain, no OTP/verification, no new refresh-token revocation reason.
/// </summary>
public interface IContactDetailsService
{
    Task<ContactChangeResult> ChangeContactDetailsAsync(ContactChangeCommand command, CancellationToken cancellationToken = default);
}

/// <summary>Outcome of an administrative User deactivation, for same-transaction audit attribution.</summary>
public sealed record UserDeactivationResult(Guid UserId, int RevokedTokenCount);

/// <summary>
/// Administrative User deactivation hook (no HTTP surface in this slice): marks the User inactive
/// and revokes every active refresh token with <c>AdminRevoked</c> in one transaction (FR-015).
/// </summary>
public interface IUserDeactivationService
{
    Task<UserDeactivationResult> DeactivateAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default);
}

/// <summary>Server-side account eligibility checks shared by login, refresh, and session resolution.</summary>
public interface IAccountEligibilityService
{
    /// <summary>
    /// Returns the verified principal when the User is active and has an active membership;
    /// otherwise throws the uniform <c>INVALID_CREDENTIALS</c> problem (login/refresh semantics).
    /// </summary>
    Task<VerifiedLogin> RequireEligibleAsync(Guid userId, CancellationToken cancellationToken = default);
}
