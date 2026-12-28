using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.IdentityAccess.Domain;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.IdentityAccess.Infrastructure;

/// <summary>User summary lookups against <c>users</c> through the owning DbContext only.</summary>
public sealed class UserDirectory(IdentityAccessDbContext context) : IUserDirectory
{
    public async Task<UserSummary?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);
        var user = await context.Set<User>().AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken).ConfigureAwait(false);
        return user is null ? null : ToSummary(user);
    }

    public async Task<UserSummary?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedEmail);
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);
        var user = await context.Set<User>().AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.NormalizedEmail == normalizedEmail, cancellationToken).ConfigureAwait(false);
        return user is null ? null : ToSummary(user);
    }

    public async Task<UserSummary?> FindByNormalizedPhoneAsync(string normalizedPhone, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedPhone);
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);
        var user = await context.Set<User>().AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.NormalizedPhone == normalizedPhone, cancellationToken).ConfigureAwait(false);
        return user is null ? null : ToSummary(user);
    }

    public async Task TouchLastLoginAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);
        var user = await context.Set<User>()
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken).ConfigureAwait(false);
        if (user is not null)
        {
            user.LastLoginAtUtc = now;
            user.UpdatedAtUtc = now;
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task DeactivateAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);
        var user = await context.Set<User>()
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken).ConfigureAwait(false);
        if (user is not null && user.IsActive)
        {
            user.IsActive = false;
            user.UpdatedAtUtc = now;
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    internal static UserSummary ToSummary(User user) => new(user.Id, user.Email, user.Phone, user.IsActive);
}
