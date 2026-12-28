using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.IdentityAccess.Domain;
using EducationManagement.Modules.IdentityAccess.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.IdentityAccess.Application;

/// <summary>
/// Administrative deactivation hook: sets <c>users.is_active = false</c> and revokes every active
/// refresh token with <c>AdminRevoked</c> in a single transaction (single SaveChanges on the
/// owning context). The caller appends the <c>AuthRefreshTokenRevoked</c> audit entry in the
/// same coordinator transaction.
/// </summary>
public sealed class UserDeactivationService(IdentityAccessDbContext context) : IUserDeactivationService
{
    public async Task<UserDeactivationResult> DeactivateAsync(
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);

        var user = await context.Set<User>()
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return new UserDeactivationResult(userId, 0);
        }

        user.IsActive = false;
        user.UpdatedAtUtc = now;

        var activeTokens = await context.Set<RefreshToken>()
            .Where(token => token.UserId == userId && token.RevokedAtUtc == null && token.ReplacedByTokenId == null)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = now;
            token.RevokedReason = RefreshTokenRevocationReasons.AdminRevoked;
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return new UserDeactivationResult(userId, activeTokens.Count);
    }
}
