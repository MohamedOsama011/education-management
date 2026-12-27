using EducationManagement.Modules.IdentityAccess.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.IdentityAccess.Infrastructure.Identity;

/// <summary>
/// Custom ASP.NET Core Identity user store mapped only to the approved <c>users</c> columns.
/// No <c>AspNet*</c> tables and no optional Identity stores (lockout, security stamp, claims,
/// tokens, roles) are enabled; the user name is the normalized email or phone identifier.
/// </summary>
public sealed class ApprovedUserStore(IdentityAccessDbContext context)
    : IUserStore<User>, IUserPasswordStore<User>
{
    public Task<IdentityResult> CreateAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        context.Set<User>().Add(user);
        return SaveAsync(cancellationToken);
    }

    public Task<IdentityResult> UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        context.Set<User>().Update(user);
        return SaveAsync(cancellationToken);
    }

    public Task<IdentityResult> DeleteAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        context.Set<User>().Remove(user);
        return SaveAsync(cancellationToken);
    }

    public Task<User?> FindByIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return Guid.TryParse(userId, out var id)
            ? context.Set<User>().FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken)
            : Task.FromResult<User?>(null);
    }

    public Task<User?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken = default)
    {
        var normalized = normalizedUserName.ToUpperInvariant();
        return context.Set<User>().FirstOrDefaultAsync(
            candidate => candidate.NormalizedEmail == normalized || candidate.NormalizedPhone == normalized,
            cancellationToken);
    }

    public Task<string?> GetPasswordHashAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<string?>(user.PasswordHash);
    }

    public Task SetPasswordHashAsync(User user, string? passwordHash, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        cancellationToken.ThrowIfCancellationRequested();
        user.PasswordHash = passwordHash ?? string.Empty;
        return Task.CompletedTask;
    }

    public Task<bool> HasPasswordAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(!string.IsNullOrEmpty(user.PasswordHash));
    }

    public Task<string?> GetUserNameAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<string?>(user.NormalizedEmail ?? user.NormalizedPhone ?? user.Email ?? user.Phone ?? user.Id.ToString());
    }

    public Task SetUserNameAsync(User user, string? userName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        cancellationToken.ThrowIfCancellationRequested();
        if (!string.IsNullOrWhiteSpace(userName))
        {
            if (userName.Contains('@', StringComparison.Ordinal))
            {
                user.Email = userName.Trim();
                user.NormalizedEmail = userName.Trim().ToUpperInvariant();
            }
            else
            {
                user.Phone = userName.Trim();
                user.NormalizedPhone = userName.Trim();
            }
        }

        return Task.CompletedTask;
    }

    public Task<string?> GetNormalizedUserNameAsync(User user, CancellationToken cancellationToken = default) =>
        GetUserNameAsync(user, cancellationToken);

    public Task SetNormalizedUserNameAsync(User user, string? normalizedName, CancellationToken cancellationToken = default) =>
        SetUserNameAsync(user, normalizedName, cancellationToken);

    public Task<string> GetUserIdAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(user.Id.ToString());
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }

    private async Task<IdentityResult> SaveAsync(CancellationToken cancellationToken)
    {
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return IdentityResult.Success;
    }
}
