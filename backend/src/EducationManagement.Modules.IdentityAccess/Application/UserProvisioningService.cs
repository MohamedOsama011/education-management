using EducationManagement.BuildingBlocks.Errors;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.IdentityAccess.Domain;
using EducationManagement.Modules.IdentityAccess.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace EducationManagement.Modules.IdentityAccess.Application;

/// <summary>
/// Provisions Users: validates the password policy, hashes through ASP.NET Core Identity
/// (<c>PasswordHasher</c>), and maps partial-unique violations to non-enumerating conflict errors.
/// </summary>
public sealed class UserProvisioningService(
    IdentityAccessDbContext context,
    IOptions<IdentityPasswordOptions> passwordOptions,
    IPasswordHasher<User> passwordHasher) : IUserProvisioner
{
    public async Task<CreatedUser> CreateUserAsync(CreateUserCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);

        if (!PasswordPolicyValidator.IsCompliant(command.Password, passwordOptions.Value))
        {
            throw new AuthProblemException(AuthErrorCodes.PasswordPolicyViolation);
        }

        var user = new User
        {
            Id = command.UserId,
            Email = command.Identifiers.Email?.StoredValue,
            NormalizedEmail = command.Identifiers.Email?.NormalizedValue,
            Phone = command.Identifiers.Phone?.StoredValue,
            NormalizedPhone = command.Identifiers.Phone?.NormalizedValue,
            IsActive = true,
            TwoFactorEnabled = false,
            LastLoginAtUtc = null,
            CreatedAtUtc = command.Now,
            UpdatedAtUtc = command.Now,
        };
        user.PasswordHash = passwordHasher.HashPassword(user, command.Password);

        context.Set<User>().Add(user);
        try
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException exception) when (IsIdentifierUniqueViolation(exception))
        {
            // Never reveal which identifier collided.
            throw new AuthProblemException(AuthErrorCodes.IdentifierConflict);
        }

        return new CreatedUser(new UserSummary(user.Id, user.Email, user.Phone, user.IsActive));
    }

    internal static bool IsPostgresUniqueViolation(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException postgres && postgres.SqlState == "23505")
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsIdentifierUniqueViolation(DbUpdateException exception) => IsPostgresUniqueViolation(exception);
}
