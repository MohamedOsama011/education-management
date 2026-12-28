using EducationManagement.Modules.IdentityAccess.Application;
using EducationManagement.Modules.IdentityAccess.Contracts;
using Xunit;

namespace EducationManagement.UnitTests.Auth;

/// <summary>DEF-07 / DEF-T05 identifier canonicalization and login classification rules.</summary>
public sealed class UserIdentifierPolicyTests
{
    private readonly UserIdentifierPolicy _policy = new();

    [Theory]
    [InlineData("  Teacher@Example.com ", "TEACHER@EXAMPLE.COM")]
    [InlineData("a@b.co", "A@B.CO")]
    public void Email_is_trimmed_and_uppercase_normalized(string input, string expectedNormalized)
    {
        var result = _policy.NormalizeEmail(input);

        Assert.True(result.IsValid);
        Assert.Equal(expectedNormalized, result.Value!.NormalizedValue);
        Assert.Equal(input.Trim(), result.Value.StoredValue);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    [InlineData("missing-domain@")]
    [InlineData("@example.com")]
    [InlineData("two@@example.com")]
    [InlineData("a@nodot")]
    public void Malformed_email_is_rejected(string? input)
    {
        Assert.False(_policy.NormalizeEmail(input).IsValid);
    }

    [Theory]
    [InlineData("01012345678")]
    [InlineData("+201012345678")]
    [InlineData("0020 1012 345678")]
    [InlineData("20-1012-345678")]
    [InlineData("201012345678")]
    [InlineData("+20 101 234 5678")]
    public void Egyptian_mobile_formats_normalize_to_digits_with_country_code_20(string input)
    {
        var result = _policy.NormalizePhone(input);

        Assert.True(result.IsValid);
        Assert.Equal("201012345678", result.Value!.NormalizedValue);
        Assert.False(result.Value.NormalizedValue.Contains('+'));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("+441234567890")]
    [InlineData("01312345678")] // 013 is not an Egyptian mobile prefix
    [InlineData("0101234567")] // too short
    [InlineData("010123456789")] // too long
    [InlineData("abc01012345678")]
    public void Non_Egyptian_mobile_formats_are_rejected(string? input)
    {
        Assert.False(_policy.NormalizePhone(input).IsValid);
    }

    [Fact]
    public void Registration_requires_at_least_one_identifier()
    {
        Assert.False(_policy.NormalizeRegistrationIdentifiers(null, null).IsValid);
        Assert.True(_policy.NormalizeRegistrationIdentifiers("a@b.co", null).IsValid);
        Assert.True(_policy.NormalizeRegistrationIdentifiers(null, "01012345678").IsValid);
        Assert.True(_policy.NormalizeRegistrationIdentifiers("a@b.co", "01012345678").IsValid);
        Assert.False(_policy.NormalizeRegistrationIdentifiers("bad", "01012345678").IsValid);
        Assert.False(_policy.NormalizeRegistrationIdentifiers("a@b.co", "123").IsValid);
    }

    [Fact]
    public void Login_input_containing_at_is_email_otherwise_phone()
    {
        var email = _policy.ClassifyLoginIdentifier(" Teacher@Example.com ");
        Assert.True(email.IsValid);
        Assert.Equal(LoginIdentifierKind.Email, email.Value!.Kind);
        Assert.Equal("TEACHER@EXAMPLE.COM", email.Value.NormalizedValue);

        var phone = _policy.ClassifyLoginIdentifier("0101 234 5678");
        Assert.True(phone.IsValid);
        Assert.Equal(LoginIdentifierKind.Phone, phone.Value!.Kind);
        Assert.Equal("201012345678", phone.Value.NormalizedValue);
    }
}
