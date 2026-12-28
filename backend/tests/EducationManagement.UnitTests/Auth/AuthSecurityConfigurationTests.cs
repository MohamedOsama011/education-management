using EducationManagement.API;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace EducationManagement.UnitTests.Auth;

/// <summary>
/// Startup validation for auth/security configuration: missing/short JWT key, invalid lifetimes,
/// insecure cookies outside Development, and malformed/wildcard/null/duplicate CORS origins fail
/// without echoing configured values.
/// </summary>
public sealed class AuthSecurityConfigurationTests
{
    private static IConfiguration Build(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static Dictionary<string, string?> Valid() => new()
    {
        ["Auth:Jwt:Issuer"] = "issuer-x",
        ["Auth:Jwt:Audience"] = "audience-x",
        ["Auth:Jwt:SigningKey"] = "unit-test-signing-key-0123456789abcdef",
        ["Cors:AllowedOrigins:0"] = "http://localhost:4200",
    };

    [Fact]
    public void Valid_configuration_materializes_defaults()
    {
        var options = StartupConfiguration.GetValidatedAuthSecurityOptions(Build(Valid()), isDevelopment: true);

        Assert.Equal(15, options.Jwt.AccessTokenLifetimeMinutes);
        Assert.Equal(7, options.RefreshToken.LifetimeDays);
        Assert.Equal("em_refresh", options.Cookies.RefreshCookieName);
        Assert.Equal(SameSiteMode.Strict, options.Cookies.SameSite);
        Assert.False(options.PublicRegistration.Enabled);
        Assert.Equal("http://localhost:4200", Assert.Single(options.CorsAllowedOrigins));
    }

    [Fact]
    public void Missing_jwt_key_fails_without_echoing_other_values()
    {
        var values = Valid();
        values.Remove("Auth:Jwt:SigningKey");
        values["Auth:Jwt:Issuer"] = "secret-issuer-value";

        var exception = Assert.Throws<InvalidOperationException>(
            () => StartupConfiguration.GetValidatedAuthSecurityOptions(Build(values), isDevelopment: true));

        Assert.Contains("Auth:Jwt:SigningKey", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-issuer-value", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Short_jwt_key_is_rejected()
    {
        var values = Valid();
        values["Auth:Jwt:SigningKey"] = "too-short";

        Assert.Throws<InvalidOperationException>(
            () => StartupConfiguration.GetValidatedAuthSecurityOptions(Build(values), isDevelopment: true));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("99999")]
    [InlineData("not-a-number")]
    public void Invalid_access_lifetime_is_rejected(string value)
    {
        var values = Valid();
        values["Auth:Jwt:AccessTokenLifetimeMinutes"] = value;

        Assert.Throws<InvalidOperationException>(
            () => StartupConfiguration.GetValidatedAuthSecurityOptions(Build(values), isDevelopment: true));
    }

    [Fact]
    public void Insecure_cookie_outside_development_is_rejected()
    {
        var values = Valid();
        values["Auth:Cookies:Secure"] = "false";
        values["Cors:AllowedOrigins:0"] = "https://app.example.com";

        Assert.Throws<InvalidOperationException>(
            () => StartupConfiguration.GetValidatedAuthSecurityOptions(Build(values), isDevelopment: false));
    }

    [Theory]
    [InlineData("*")]
    [InlineData("null")]
    [InlineData("not a uri")]
    [InlineData("https://app.example.com/path")]
    [InlineData("https://app.example.com/")]
    public void Malformed_or_wildcard_cors_origins_are_rejected(string origin)
    {
        var values = Valid();
        values["Cors:AllowedOrigins:0"] = origin;

        Assert.Throws<InvalidOperationException>(
            () => StartupConfiguration.GetValidatedAuthSecurityOptions(Build(values), isDevelopment: true));
    }

    [Fact]
    public void Duplicate_cors_origins_are_rejected()
    {
        var values = Valid();
        values["Cors:AllowedOrigins:1"] = "http://localhost:4200";

        Assert.Throws<InvalidOperationException>(
            () => StartupConfiguration.GetValidatedAuthSecurityOptions(Build(values), isDevelopment: true));
    }

    [Fact]
    public void Http_cors_origin_outside_development_is_rejected()
    {
        var values = Valid();
        values["Cors:AllowedOrigins:0"] = "http://localhost:4200";

        Assert.Throws<InvalidOperationException>(
            () => StartupConfiguration.GetValidatedAuthSecurityOptions(Build(values), isDevelopment: false));
    }

    [Fact]
    public void Cookie_domain_setting_is_rejected()
    {
        var values = Valid();
        values["Auth:Cookies:Domain"] = "example.com";

        Assert.Throws<InvalidOperationException>(
            () => StartupConfiguration.GetValidatedAuthSecurityOptions(Build(values), isDevelopment: true));
    }
}
