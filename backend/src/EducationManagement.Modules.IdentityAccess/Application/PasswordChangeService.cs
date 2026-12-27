using EducationManagement.BuildingBlocks.Errors;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.IdentityAccess.Domain;
using EducationManagement.Modules.IdentityAccess.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EducationManagement.Modules.IdentityAccess.Application;

/// <summary>
/// Password change: current-password verification, configured policy enforcement, hash update,
/// and revocation of all active refresh tokens with <c>PasswordChanged</c> — atomically.
/// Failed attempts change nothing and revoke nothing.
/// </summary>
public sealed class PasswordChangeService(
    IdentityAccessDbContext context,
    IPasswordHasher<User> passwordHasher,
    IOptions<IdentityPasswordOptions> passwordOptions) : IPasswordChangeService
{
    public async Task ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);

        if (string.IsNullOrEmpty(currentPassword))
        {
            throw new AuthProblemException(AuthErrorCodes.CurrentPasswordInvalid);
        }

        var user = await context.Set<User>()
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            throw new AuthProblemException(AuthErrorCodes.CurrentPasswordInvalid);
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword);
        if (verification == PasswordVerificationResult.Failed)
        {
            throw new AuthProblemException(AuthErrorCodes.CurrentPasswordInvalid);
        }

        if (!PasswordPolicyValidator.IsCompliant(newPassword, passwordOptions.Value))
        {
            throw new AuthProblemException(AuthErrorCodes.PasswordPolicyViolation);
        }

        user.PasswordHash = passwordHasher.HashPassword(user, newPassword);
        user.UpdatedAtUtc = now;

        var activeTokens = await context.Set<RefreshToken>()
            .Where(token => token.UserId == userId && token.RevokedAtUtc == null && token.ReplacedByTokenId == null)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = now;
            token.RevokedReason = RefreshTokenRevocationReasons.PasswordChanged;
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
