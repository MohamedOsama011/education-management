using System.Net.Mail;
using EducationManagement.Modules.IdentityAccess.Contracts;

namespace EducationManagement.Modules.IdentityAccess.Application;

/// <summary>
/// Implements the approved DEF-07 / DEF-T05 identifier policy:
/// trimmed/uppercase email, Egyptian mobile normalization to digits-only international form with
/// country code 20 and no plus sign, at-least-one registration identifier, and <c>@</c>-based
/// login classification.
/// </summary>
public sealed class UserIdentifierPolicy : IUserIdentifierPolicy
{
    private const int MaximumEmailLength = 320;

    private const int MaximumPhoneLength = 32;

    private const string EgyptCountryCode = "20";

    public IdentifierPolicyOutcome<NormalizedEmail> NormalizeEmail(string? email)
    {
        if (email is null)
        {
            return IdentifierPolicyOutcome<NormalizedEmail>.Failure(IdentifierPolicyErrors.InvalidEmail);
        }

        var trimmed = email.Trim();
        if (trimmed.Length == 0
            || trimmed.Length > MaximumEmailLength
            || trimmed.Contains('@', StringComparison.Ordinal) is false
            || trimmed.Count(character => character == '@') != 1
            || trimmed.Any(char.IsWhiteSpace)
            || !MailAddress.TryCreate(trimmed, out var address)
            || !string.Equals(address.Address, trimmed, StringComparison.OrdinalIgnoreCase))
        {
            return IdentifierPolicyOutcome<NormalizedEmail>.Failure(IdentifierPolicyErrors.InvalidEmail);
        }

        var atIndex = trimmed.IndexOf('@', StringComparison.Ordinal);
        var localPart = trimmed[..atIndex];
        var domainPart = trimmed[(atIndex + 1)..];

        if (localPart.Length == 0
            || domainPart.Length == 0
            || localPart.Length > 64
            || localPart.StartsWith('.')
            || localPart.EndsWith('.')
            || localPart.Contains("..", StringComparison.Ordinal)
            || domainPart.StartsWith('.')
            || domainPart.EndsWith('.')
            || domainPart.Contains("..", StringComparison.Ordinal)
            || !domainPart.Contains('.', StringComparison.Ordinal))
        {
            return IdentifierPolicyOutcome<NormalizedEmail>.Failure(IdentifierPolicyErrors.InvalidEmail);
        }

        return IdentifierPolicyOutcome<NormalizedEmail>.Success(
            new NormalizedEmail(trimmed, trimmed.ToUpperInvariant()));
    }

    public IdentifierPolicyOutcome<NormalizedPhone> NormalizePhone(string? phone)
    {
        if (phone is null)
        {
            return IdentifierPolicyOutcome<NormalizedPhone>.Failure(IdentifierPolicyErrors.InvalidPhone);
        }

        var trimmed = phone.Trim();
        if (trimmed.Length == 0 || trimmed.Length > MaximumPhoneLength)
        {
            return IdentifierPolicyOutcome<NormalizedPhone>.Failure(IdentifierPolicyErrors.InvalidPhone);
        }

        var compact = new char[trimmed.Length];
        var compactLength = 0;
        foreach (var character in trimmed)
        {
            if (char.IsWhiteSpace(character) || character == '-')
            {
                continue;
            }

            if (character is not ((>= '0' and <= '9') or '+'))
            {
                return IdentifierPolicyOutcome<NormalizedPhone>.Failure(IdentifierPolicyErrors.InvalidPhone);
            }

            compact[compactLength++] = character;
        }

        var digits = new string(compact, 0, compactLength);
        if (digits.Length == 0 || digits.Contains('+', StringComparison.Ordinal) && !digits.StartsWith('+'))
        {
            return IdentifierPolicyOutcome<NormalizedPhone>.Failure(IdentifierPolicyErrors.InvalidPhone);
        }

        string? nationalSubscriberNumber = null;
        if (digits.StartsWith("+20", StringComparison.Ordinal))
        {
            nationalSubscriberNumber = digits[3..];
        }
        else if (digits.StartsWith("0020", StringComparison.Ordinal))
        {
            nationalSubscriberNumber = digits[4..];
        }
        else if (digits.StartsWith(EgyptCountryCode, StringComparison.Ordinal) && digits.Length == 12)
        {
            nationalSubscriberNumber = digits[2..];
        }
        else if (digits.StartsWith('0') && digits.Length == 11)
        {
            nationalSubscriberNumber = digits[1..];
        }

        if (nationalSubscriberNumber is null
            || nationalSubscriberNumber.Length != 10
            || !nationalSubscriberNumber.All(char.IsAsciiDigit)
            || nationalSubscriberNumber[0] != '1'
            || nationalSubscriberNumber[1] is not ('0' or '1' or '2' or '5'))
        {
            return IdentifierPolicyOutcome<NormalizedPhone>.Failure(IdentifierPolicyErrors.InvalidPhone);
        }

        var normalized = EgyptCountryCode + nationalSubscriberNumber;
        return IdentifierPolicyOutcome<NormalizedPhone>.Success(new NormalizedPhone(trimmed, normalized));
    }

    public IdentifierPolicyOutcome<NormalizedContactIdentifiers> NormalizeRegistrationIdentifiers(
        string? email,
        string? phone)
    {
        if (email is null && phone is null)
        {
            return IdentifierPolicyOutcome<NormalizedContactIdentifiers>.Failure(
                IdentifierPolicyErrors.IdentifierRequired);
        }

        NormalizedEmail? normalizedEmail = null;
        NormalizedPhone? normalizedPhone = null;
        var errors = new List<string>(capacity: 2);

        if (email is not null)
        {
            var emailResult = NormalizeEmail(email);
            if (emailResult.IsValid)
            {
                normalizedEmail = emailResult.Value;
            }
            else
            {
                errors.AddRange(emailResult.Errors);
            }
        }

        if (phone is not null)
        {
            var phoneResult = NormalizePhone(phone);
            if (phoneResult.IsValid)
            {
                normalizedPhone = phoneResult.Value;
            }
            else
            {
                errors.AddRange(phoneResult.Errors);
            }
        }

        if (errors.Count > 0)
        {
            return IdentifierPolicyOutcome<NormalizedContactIdentifiers>.Failure([.. errors.Distinct(StringComparer.Ordinal)]);
        }

        return IdentifierPolicyOutcome<NormalizedContactIdentifiers>.Success(
            new NormalizedContactIdentifiers(normalizedEmail, normalizedPhone));
    }

    public IdentifierPolicyOutcome<LoginIdentifier> ClassifyLoginIdentifier(string? identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return IdentifierPolicyOutcome<LoginIdentifier>.Failure(IdentifierPolicyErrors.InvalidIdentifier);
        }

        var trimmed = identifier.Trim();
        if (trimmed.Contains('@', StringComparison.Ordinal))
        {
            var emailResult = NormalizeEmail(trimmed);
            return emailResult.IsValid
                ? IdentifierPolicyOutcome<LoginIdentifier>.Success(
                    new LoginIdentifier(LoginIdentifierKind.Email, emailResult.Value!.StoredValue, emailResult.Value.NormalizedValue))
                : IdentifierPolicyOutcome<LoginIdentifier>.Failure(IdentifierPolicyErrors.InvalidIdentifier);
        }

        var phoneResult = NormalizePhone(trimmed);
        return phoneResult.IsValid
            ? IdentifierPolicyOutcome<LoginIdentifier>.Success(
                new LoginIdentifier(LoginIdentifierKind.Phone, phoneResult.Value!.StoredValue, phoneResult.Value.NormalizedValue))
            : IdentifierPolicyOutcome<LoginIdentifier>.Failure(IdentifierPolicyErrors.InvalidIdentifier);
    }
}
