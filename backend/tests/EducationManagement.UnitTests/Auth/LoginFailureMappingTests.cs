using EducationManagement.BuildingBlocks.Errors;
using Xunit;

namespace EducationManagement.UnitTests.Auth;

/// <summary>Stable auth error-code to HTTP mapping used for every uniform/non-enumerating failure.</summary>
public sealed class LoginFailureMappingTests
{
    [Theory]
    [InlineData(AuthErrorCodes.ValidationFailed, 400)]
    [InlineData(AuthErrorCodes.IdentifierConflict, 409)]
    [InlineData(AuthErrorCodes.CurrentPasswordInvalid, 400)]
    [InlineData(AuthErrorCodes.PasswordPolicyViolation, 400)]
    [InlineData(AuthErrorCodes.AuthenticationRequired, 401)]
    [InlineData(AuthErrorCodes.InvalidCredentials, 401)]
    [InlineData(AuthErrorCodes.RefreshTokenInvalid, 401)]
    [InlineData(AuthErrorCodes.RefreshTokenReused, 401)]
    [InlineData(AuthErrorCodes.TenantAccessDenied, 403)]
    [InlineData(AuthErrorCodes.CsrfValidationFailed, 403)]
    [InlineData(AuthErrorCodes.RateLimitExceeded, 429)]
    [InlineData(AuthErrorCodes.ResourceNotFound, 404)]
    public void Auth_codes_map_to_contract_statuses(string code, int expectedStatus)
    {
        Assert.Equal(expectedStatus, AuthErrorCatalog.DefinitionFor(code).StatusCode);
    }

    [Fact]
    public void Credential_and_token_failures_share_no_enumerating_details()
    {
        // Every credential-family detail is generic: none names accounts, identifiers, or state.
        foreach (var code in new[]
        {
            AuthErrorCodes.InvalidCredentials,
            AuthErrorCodes.RefreshTokenInvalid,
            AuthErrorCodes.IdentifierConflict,
        })
        {
            var detail = AuthErrorCatalog.DefinitionFor(code).Detail;
            Assert.DoesNotContain("email", detail, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("phone", detail, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("not exist", detail, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("wrong", detail, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Unknown_codes_are_not_auth_codes()
    {
        Assert.False(AuthErrorCatalog.IsAuthCode("SOMETHING_ELSE"));
        Assert.Throws<ArgumentOutOfRangeException>(() => AuthErrorCatalog.DefinitionFor("SOMETHING_ELSE"));
    }
}
