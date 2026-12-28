using EducationManagement.BuildingBlocks.Errors;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.IdentityAccess.Domain;
using EducationManagement.Modules.IdentityAccess.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EducationManagement.Modules.IdentityAccess.Application;

/// <summary>
/// Credential verification for login: deterministic <c>@</c> classification, Identity password
/// verification (with a dummy-hash path when no User exists), active-User and active-membership
/// checks. Every failure is the uniform <c>INVALID_CREDENTIALS</c> problem.
/// </summary>
public sealed class LoginService(
    IdentityAccessDbContext context,
    IUserIdentifierPolicy identifierPolicy,
    IPasswordHasher<User> passwordHasher) : ILoginService, IAccountEligibilityService
{
    private static readonly Lazy<string> DummyHash = new(
        () => new PasswordHasher<User>().HashPassword(new User(), "dummy-verification-value-000"));

    public async Task<VerifiedLogin> VerifyLoginAsync(LoginVerificationCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);

        var classification = identifierPolicy.ClassifyLoginIdentifier(command.Identifier);
        if (!classification.IsValid)
        {
            VerifyDummy(command.Password);
            throw InvalidCredentials();
        }

        var identifier = classification.Value!;
        var user = identifier.Kind == LoginIdentifierKind.Email
            ? await context.Set<User>().FirstOrDefaultAsync(
                candidate => candidate.NormalizedEmail == identifier.NormalizedValue, cancellationToken).ConfigureAwait(false)
            : await context.Set<User>().FirstOrDefaultAsync(
                candidate => candidate.NormalizedPhone == identifier.NormalizedValue, cancellationToken).ConfigureAwait(false);

        if (user is null)
        {
            VerifyDummy(command.Password);
            throw InvalidCredentials();
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, command.Password);
        if (verification == PasswordVerificationResult.Failed || !user.IsActive)
        {
            throw InvalidCredentials();
        }

        var membership = await context.Set<TenantMembership>().AsNoTracking()
            .FirstOrDefaultAsync(
                candidate => candidate.UserId == user.Id && candidate.Status == MembershipStatuses.Active,
                cancellationToken).ConfigureAwait(false);
        if (membership is null)
        {
            throw InvalidCredentials();
        }

        return new VerifiedLogin(
            new UserSummary(user.Id, user.Email, user.Phone, user.IsActive),
            MembershipProvisioner.ToSummary(membership));
    }

    public async Task<VerifiedLogin> RequireEligibleAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        PostgresTransactionEnvironment.EnlistCurrentTransaction(context);

        var user = await context.Set<User>().AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken).ConfigureAwait(false);
        if (user is null || !user.IsActive)
        {
            throw InvalidCredentials();
        }

        var membership = await context.Set<TenantMembership>().AsNoTracking()
            .FirstOrDefaultAsync(
                candidate => candidate.UserId == userId && candidate.Status == MembershipStatuses.Active,
                cancellationToken).ConfigureAwait(false);
        if (membership is null)
        {
            throw InvalidCredentials();
        }

        return new VerifiedLogin(
            new UserSummary(user.Id, user.Email, user.Phone, user.IsActive),
            MembershipProvisioner.ToSummary(membership));
    }

    private void VerifyDummy(string password)
    {
        // Constant-work path so unknown/malformed identifiers do not short-circuit password work.
        _ = passwordHasher.VerifyHashedPassword(new User(), DummyHash.Value, password ?? string.Empty);
    }

    private static AuthProblemException InvalidCredentials() => new(AuthErrorCodes.InvalidCredentials);
}
