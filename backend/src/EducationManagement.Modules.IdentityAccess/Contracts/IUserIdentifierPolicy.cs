namespace EducationManagement.Modules.IdentityAccess.Contracts;

/// <summary>Stable field-level validation codes returned by the identifier policy.</summary>
public static class IdentifierPolicyErrors
{
    public const string IdentifierRequired = "identifier_required";

    public const string InvalidEmail = "invalid_email";

    public const string InvalidPhone = "invalid_phone";

    public const string InvalidIdentifier = "invalid_identifier";
}

/// <summary>Whether a login identifier is treated as an email address or an Egyptian mobile number.</summary>
public enum LoginIdentifierKind
{
    Email,
    Phone,
}

/// <summary>A trimmed email value paired with its uppercase normalized lookup value.</summary>
public sealed record NormalizedEmail(string StoredValue, string NormalizedValue);

/// <summary>A supplied phone value paired with its digits-only international normalized lookup value.</summary>
public sealed record NormalizedPhone(string StoredValue, string NormalizedValue);

/// <summary>Approved registration/contact identifier pairs.</summary>
public sealed record NormalizedContactIdentifiers(NormalizedEmail? Email, NormalizedPhone? Phone);

/// <summary>A classified and canonicalized login identifier.</summary>
public sealed record LoginIdentifier(LoginIdentifierKind Kind, string StoredValue, string NormalizedValue);

/// <summary>Outcome of applying the approved identifier policy without leaking conflict details.</summary>
public sealed record IdentifierPolicyOutcome<T>(T? Value, IReadOnlyList<string> Errors)
    where T : class
{
    public bool IsValid => Value is not null && Errors.Count == 0;

    public static IdentifierPolicyOutcome<T> Success(T value) => new(value, []);

    public static IdentifierPolicyOutcome<T> Failure(params string[] errors) => new(default, errors);
}

/// <summary>
/// Applies the approved email/phone canonicalization and login classification policy.
/// Implementations never reveal whether an email or phone matched an existing account.
/// </summary>
public interface IUserIdentifierPolicy
{
    IdentifierPolicyOutcome<NormalizedEmail> NormalizeEmail(string? email);

    IdentifierPolicyOutcome<NormalizedPhone> NormalizePhone(string? phone);

    IdentifierPolicyOutcome<NormalizedContactIdentifiers> NormalizeRegistrationIdentifiers(string? email, string? phone);

    IdentifierPolicyOutcome<LoginIdentifier> ClassifyLoginIdentifier(string? identifier);
}
