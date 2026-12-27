namespace EducationManagement.Modules.IdentityAccess.Contracts;

/// <summary>Outcome kinds for a refresh-token rotation attempt.</summary>
public enum RefreshRotationOutcome
{
    Rotated,

    /// <summary>The presented token was already rotated away; its family has been revoked.</summary>
    Reused,

    /// <summary>Missing, malformed, expired, unknown, or revoked token.</summary>
    Invalid,
}

/// <summary>Result of issuing a new refresh-token family at login.</summary>
public sealed record RefreshTokenIssuance(string RawToken, Guid TokenId, Guid FamilyId, Guid UserId);

/// <summary>Result of a rotation attempt. Raw tokens appear only on <see cref="RefreshRotationOutcome.Rotated"/>.</summary>
public sealed record RefreshRotationResult(
    RefreshRotationOutcome Outcome,
    string? NewRawToken,
    Guid? UserId,
    Guid? FamilyId);

/// <summary>Result of revoking the token presented at logout, when it was known and active.</summary>
public sealed record PresentedTokenRevocation(bool RevokedActiveToken, Guid? UserId, Guid? FamilyId);

/// <summary>
/// Refresh-token lifecycle contract: SHA-256 hash storage only, new family per login, row-locked
/// rotation, reuse family revocation, and revocation with the approved reasons only.
/// </summary>
public interface IRefreshTokenService
{
    /// <summary>Creates a new family with one active token; returns the raw token for cookie transport only.</summary>
    Task<RefreshTokenIssuance> IssueNewFamilyAsync(
        Guid userId,
        DateTimeOffset now,
        string? clientIp,
        string? userAgent,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Rotates a presented raw token under a row lock. Reuse of an already-rotated token revokes
    /// the whole family with <c>ReuseDetected</c> and reports <see cref="RefreshRotationOutcome.Reused"/>.
    /// Must run inside the shared transaction coordinator so locking and writes are atomic.
    /// </summary>
    Task<RefreshRotationResult> RotateAsync(
        string rawToken,
        DateTimeOffset now,
        string? clientIp,
        string? userAgent,
        CancellationToken cancellationToken = default);

    /// <summary>Revokes the presented token's family (<c>Logout</c>); safe no-op for unknown tokens.</summary>
    Task<PresentedTokenRevocation> RevokePresentedAsync(
        string? rawToken,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);

    /// <summary>Revokes every active token of a family with the given approved reason.</summary>
    Task RevokeFamilyAsync(Guid familyId, string reason, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>Revokes every active token of a User with the given approved reason.</summary>
    Task RevokeAllForUserAsync(Guid userId, string reason, DateTimeOffset now, CancellationToken cancellationToken = default);
}
