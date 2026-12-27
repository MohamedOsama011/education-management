using EducationManagement.Modules.IdentityAccess.Application;
using EducationManagement.Modules.IdentityAccess.Contracts;
using Xunit;

namespace EducationManagement.UnitTests.Auth;

/// <summary>Configured password-policy bounds and contact-change validation rules.</summary>
public sealed class PasswordAndContactPolicyTests
{
    private static readonly IdentityPasswordOptions DefaultOptions = new()
    {
        MinimumLength = 12,
        MaximumLength = 128,
        RequireUppercase = true,
        RequireLowercase = true,
        RequireDigit = true,
        RequireNonAlphanumeric = true,
    };

    [Theory]
    [InlineData("Str0ng!Passw0rd", true)]
    [InlineData("short1!A", false)] // below minimum length
    [InlineData("alllowercase1!xx", false)] // no uppercase
    [InlineData("ALLUPPERCASE1!XX", false)] // no lowercase
    [InlineData("NoDigitsHere!!xx", false)] // no digit
    [InlineData("NoSymbolsHere123", false)] // no non-alphanumeric
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Password_policy_enforces_configured_bounds(string? password, bool expected)
    {
        Assert.Equal(expected, PasswordPolicyValidator.IsCompliant(password, DefaultOptions));
    }

    [Fact]
    public void Password_policy_enforces_maximum_length()
    {
        var tooLong = new string('a', 120) + "A1!" + new string('b', 20);
        Assert.False(PasswordPolicyValidator.IsCompliant(tooLong, DefaultOptions));
    }

    [Fact]
    public void Contact_policy_requires_at_least_one_remaining_identifier()
    {
        var policy = new UserIdentifierPolicy();
        // Registration/contact normalization: identifiers are paired + at-least-one enforced.
        Assert.False(policy.NormalizeRegistrationIdentifiers(null, null).IsValid);
        Assert.True(policy.NormalizeRegistrationIdentifiers("keep@example.com", null).IsValid);
        Assert.True(policy.NormalizeRegistrationIdentifiers(null, "01012345678").IsValid);
    }
}
