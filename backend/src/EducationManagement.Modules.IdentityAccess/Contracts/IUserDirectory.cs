namespace EducationManagement.Modules.IdentityAccess.Contracts;

/// <summary>Safe public view of a User. Never carries password hashes or token material.</summary>
public sealed record UserSummary(Guid Id, string? Email, string? Phone, bool IsActive);

/// <summary>Command to provision a new User from already-canonicalized identifiers.</summary>
public sealed record CreateUserCommand(
    NormalizedContactIdentifiers Identifiers,
    string Password,
    DateTimeOffset Now,
    Guid UserId);

/// <summary>Result of successful User provisioning.</summary>
public sealed record CreatedUser(UserSummary User);

/// <summary>Read contract for User summaries; lookups use the approved partial unique indexes.</summary>
public interface IUserDirectory
{
    Task<UserSummary?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<UserSummary?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    Task<UserSummary?> FindByNormalizedPhoneAsync(string normalizedPhone, CancellationToken cancellationToken = default);

    /// <summary>Sets <c>last_login_at_utc</c> for a successful login (same transaction as the caller).</summary>
    Task TouchLastLoginAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>Marks a User inactive (administrative deactivation hook; no HTTP surface).</summary>
    Task DeactivateAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default);
}

/// <summary>Write contract for provisioning Users; hashes passwords through ASP.NET Core Identity.</summary>
public interface IUserProvisioner
{
    /// <summary>
    /// Creates an active User. Duplicate normalized identifiers map to a stable non-enumerating
    /// <c>IDENTIFIER_CONFLICT</c> problem; password-policy failures map to
    /// <c>PASSWORD_POLICY_VIOLATION</c>. The caller owns the surrounding transaction.
    /// </summary>
    Task<CreatedUser> CreateUserAsync(CreateUserCommand command, CancellationToken cancellationToken = default);
}
