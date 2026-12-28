using EducationManagement.BuildingBlocks.Errors;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.IdentityAccess.Domain;
using EducationManagement.Modules.IdentityAccess.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.IdentityAccess.Application;

/// <summary>
/// Contact-details change: current password required, approved canonicalization/uniqueness,
/// omitted fields unchanged, at least one identifier must remain. No OTP/verification side
/// effect and no refresh-token revocation (and no new revocation reason) for contact changes.
/// </summary>
public sealed class ContactDetailsService(
    IdentityAccessDbContext context,
    IUserIdentifierPolicy identifierPolicy,
    IPasswordHasher<User> passwordHasher) : IContactDetailsService
{
    public async Task<ContactChangeResult> ChangeContactDetailsAsync(
        ContactChangeCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);

        if (string.IsNullOrEmpty(command.CurrentPassword))
        {
            throw new AuthProblemException(AuthErrorCodes.CurrentPasswordInvalid);
        }

        var user = await context.Set<User>()
            .FirstOrDefaultAsync(candidate => candidate.Id == command.UserId, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            throw new AuthProblemException(AuthErrorCodes.CurrentPasswordInvalid);
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, command.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
        {
            throw new AuthProblemException(AuthErrorCodes.CurrentPasswordInvalid);
        }

        if (!command.EmailSupplied && !command.PhoneSupplied)
        {
            throw new AuthProblemException(AuthErrorCodes.ValidationFailed);
        }

        NormalizedEmail? newEmail = null;
        NormalizedPhone? newPhone = null;
        if (command.EmailSupplied)
        {
            var result = identifierPolicy.NormalizeEmail(command.Email);
            if (!result.IsValid)
            {
                throw new AuthProblemException(AuthErrorCodes.ValidationFailed);
            }

            newEmail = result.Value;
        }

        if (command.PhoneSupplied)
        {
            var result = identifierPolicy.NormalizePhone(command.Phone);
            if (!result.IsValid)
            {
                throw new AuthProblemException(AuthErrorCodes.ValidationFailed);
            }

            newPhone = result.Value;
        }

        var resultingEmail = command.EmailSupplied ? newEmail!.StoredValue : user.Email;
        var resultingPhone = command.PhoneSupplied ? newPhone!.StoredValue : user.Phone;
        if (resultingEmail is null && resultingPhone is null)
        {
            throw new AuthProblemException(AuthErrorCodes.ValidationFailed);
        }

        var previousEmail = user.Email;
        var previousPhone = user.Phone;
        if (command.EmailSupplied)
        {
            user.Email = newEmail!.StoredValue;
            user.NormalizedEmail = newEmail.NormalizedValue;
        }

        if (command.PhoneSupplied)
        {
            user.Phone = newPhone!.StoredValue;
            user.NormalizedPhone = newPhone.NormalizedValue;
        }

        user.UpdatedAtUtc = command.Now;
        try
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException exception) when (UserProvisioningService.IsPostgresUniqueViolation(exception))
        {
            throw new AuthProblemException(AuthErrorCodes.IdentifierConflict);
        }

        return new ContactChangeResult(user.Email, user.Phone, previousEmail, previousPhone);
    }
}
