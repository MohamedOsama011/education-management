using System.Security.Cryptography;
using System.Text;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.IdentityAccess.Domain;
using EducationManagement.Modules.IdentityAccess.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EducationManagement.Modules.IdentityAccess.Application;

/// <summary>
/// Refresh-token lifecycle: 256-bit raw tokens transported only in the <c>em_refresh</c> cookie,
/// SHA-256 hashes persisted, new family per login, row-locked rotation with reuse detection.
/// </summary>
public sealed class RefreshTokenService(
    IdentityAccessDbContext context,
    IOptions<RefreshTokenOptionsSettings> options) : IRefreshTokenService
{
    public static string ComputeHash(string rawToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static string GenerateRawToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public async Task<RefreshTokenIssuance> IssueNewFamilyAsync(
        Guid userId,
        DateTimeOffset now,
        string? clientIp,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);

        var rawToken = GenerateRawToken();
        var token = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = ComputeHash(rawToken),
            FamilyId = Guid.NewGuid(),
            IssuedAtUtc = now,
            ExpiresAtUtc = now.AddDays(options.Value.LifetimeDays),
            CreatedByIp = ParseIp(clientIp),
            UserAgent = TruncateUserAgent(userAgent),
        };
        context.Set<RefreshToken>().Add(token);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new RefreshTokenIssuance(rawToken, token.Id, token.FamilyId, userId);
    }

    public async Task<RefreshRotationResult> RotateAsync(
        string rawToken,
        DateTimeOffset now,
        string? clientIp,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);

        var hash = ComputeHash(rawToken);
        var presented = await LockByHashAsync(hash, cancellationToken).ConfigureAwait(false);
        if (presented is null)
        {
            return new RefreshRotationResult(RefreshRotationOutcome.Invalid, null, null, null);
        }

        // FR-013: presenting an already-replaced OR already-revoked token is reuse.
        // Unknown/malformed (handled above) and merely-expired tokens stay INVALID below.
        if (presented.IsReplaced || presented.RevokedAtUtc is not null)
        {
            await RevokeFamilyForReuseAsync(presented.FamilyId, now, cancellationToken).ConfigureAwait(false);
            return new RefreshRotationResult(RefreshRotationOutcome.Reused, null, presented.UserId, presented.FamilyId);
        }

        if (!presented.IsUsable(now))
        {
            return new RefreshRotationResult(RefreshRotationOutcome.Invalid, null, presented.UserId, presented.FamilyId);
        }

        var newRawToken = GenerateRawToken();
        var successor = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = presented.UserId,
            TokenHash = ComputeHash(newRawToken),
            FamilyId = presented.FamilyId,
            IssuedAtUtc = now,
            ExpiresAtUtc = now.AddDays(options.Value.LifetimeDays),
            CreatedByIp = ParseIp(clientIp),
            UserAgent = TruncateUserAgent(userAgent),
        };
        context.Set<RefreshToken>().Add(successor);
        presented.ReplacedByTokenId = successor.Id;
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new RefreshRotationResult(RefreshRotationOutcome.Rotated, newRawToken, presented.UserId, presented.FamilyId);
    }

    public async Task<PresentedTokenRevocation> RevokePresentedAsync(
        string? rawToken,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return new PresentedTokenRevocation(false, null, null);
        }

        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);
        var hash = ComputeHash(rawToken);
        var presented = await LockByHashAsync(hash, cancellationToken).ConfigureAwait(false);
        if (presented is null || !presented.IsUsable(now))
        {
            return new PresentedTokenRevocation(false, presented?.UserId, presented?.FamilyId);
        }

        await RevokeFamilyRowsAsync(presented.FamilyId, RefreshTokenRevocationReasons.Logout, now, cancellationToken)
            .ConfigureAwait(false);
        return new PresentedTokenRevocation(true, presented.UserId, presented.FamilyId);
    }

    public async Task RevokeFamilyAsync(Guid familyId, string reason, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        ValidateReason(reason);
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);
        await RevokeFamilyRowsAsync(familyId, reason, now, cancellationToken).ConfigureAwait(false);
    }

    public async Task RevokeAllForUserAsync(Guid userId, string reason, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        ValidateReason(reason);
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);

        var active = await context.Set<RefreshToken>()
            .Where(token => token.UserId == userId && token.RevokedAtUtc == null && token.ReplacedByTokenId == null)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var token in active)
        {
            token.RevokedAtUtc = now;
            token.RevokedReason = reason;
        }

        if (active.Count > 0)
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RevokeFamilyForReuseAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // FR-013: every token in the family ends revoked with ReuseDetected.
        var family = await context.Set<RefreshToken>()
            .Where(token => token.FamilyId == familyId)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var token in family)
        {
            token.RevokedAtUtc ??= now;
            token.RevokedReason = RefreshTokenRevocationReasons.ReuseDetected;
        }

        if (family.Count > 0)
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RevokeFamilyRowsAsync(Guid familyId, string reason, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // Ordinary revocations only touch still-usable tokens.
        var active = await context.Set<RefreshToken>()
            .Where(token => token.FamilyId == familyId && token.RevokedAtUtc == null && token.ReplacedByTokenId == null)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var token in active)
        {
            token.RevokedAtUtc = now;
            token.RevokedReason = reason;
        }

        if (active.Count > 0)
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<RefreshToken?> LockByHashAsync(string hash, CancellationToken cancellationToken)
    {
        // Explicit row lock so concurrent refreshes of one token serialize inside the transaction.
        if (PostgresTransactionEnvironment.Current is not null)
        {
            var locked = await context.Set<RefreshToken>()
                .FromSqlInterpolated($"SELECT * FROM refresh_tokens WHERE token_hash = {hash} FOR UPDATE")
                .AsNoTracking()
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
            if (locked is null)
            {
                return null;
            }

            // Re-load tracked so EF updates the locked row.
            return await context.Set<RefreshToken>()
                .FirstOrDefaultAsync(token => token.Id == locked.Id, cancellationToken).ConfigureAwait(false);
        }

        return await context.Set<RefreshToken>()
            .FirstOrDefaultAsync(token => token.TokenHash == hash, cancellationToken).ConfigureAwait(false);
    }

    private static void ValidateReason(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (!RefreshTokenRevocationReasons.All.Contains(reason))
        {
            throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown refresh-token revocation reason.");
        }
    }

    private static System.Net.IPAddress? ParseIp(string? clientIp) =>
        System.Net.IPAddress.TryParse(clientIp, out var parsed) ? parsed : null;

    private static string? TruncateUserAgent(string? userAgent) =>
        string.IsNullOrWhiteSpace(userAgent) ? null : (userAgent.Length > 512 ? userAgent[..512] : userAgent.Trim());
}
