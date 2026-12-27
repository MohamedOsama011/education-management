using EducationManagement.Modules.IdentityAccess.Contracts;

namespace EducationManagement.Modules.IdentityAccess.Application;

/// <summary>
/// Pure configurable password-policy check (length bounds plus character classes), applied
/// server-side in addition to the ASP.NET Core Identity validators.
/// </summary>
public static class PasswordPolicyValidator
{
    public static bool IsCompliant(string? password, IdentityPasswordOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrEmpty(password)
            || password.Length < options.MinimumLength
            || password.Length > options.MaximumLength)
        {
            return false;
        }

        if (options.RequireUppercase && !password.Any(char.IsUpper))
        {
            return false;
        }

        if (options.RequireLowercase && !password.Any(char.IsLower))
        {
            return false;
        }

        if (options.RequireDigit && !password.Any(char.IsDigit))
        {
            return false;
        }

        if (options.RequireNonAlphanumeric && password.All(char.IsLetterOrDigit))
        {
            return false;
        }

        return true;
    }
}
