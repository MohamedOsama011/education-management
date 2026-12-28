using EducationManagement.API.Auth.Requests;
using EducationManagement.API.Auth.Validators;
using Xunit;

namespace EducationManagement.UnitTests.Auth;

/// <summary>Registration request presence validation (identifier format itself is policy-owned).</summary>
public sealed class RegistrationValidationTests
{
    private readonly RegisterRequestValidator _validator = new();

    [Fact]
    public void Valid_registration_shape_passes()
    {
        var result = _validator.Validate(new RegisterRequest("a@b.co", null, "Str0ng!Passw0rd", "Studio"));
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null, "Studio")]
    [InlineData("", "Studio")]
    [InlineData("Str0ng!Passw0rd", null)]
    [InlineData("Str0ng!Passw0rd", "")]
    [InlineData("Str0ng!Passw0rd", "   ")]
    public void Missing_password_or_tenant_name_fails(string? password, string? tenantName)
    {
        var result = _validator.Validate(new RegisterRequest("a@b.co", null, password, tenantName));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Login_validator_requires_identifier_and_password()
    {
        var validator = new LoginRequestValidator();
        Assert.False(validator.Validate(new LoginRequest(null, "x")).IsValid);
        Assert.False(validator.Validate(new LoginRequest("a@b.co", null)).IsValid);
        Assert.True(validator.Validate(new LoginRequest("a@b.co", "x")).IsValid);
    }
}
