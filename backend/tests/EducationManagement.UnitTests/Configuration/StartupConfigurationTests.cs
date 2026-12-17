using EducationManagement.API;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace EducationManagement.UnitTests.Configuration;

/// <summary>
/// Covers the startup failure paths for <c>ConnectionStrings__Default</c>:
/// missing, malformed, or incomplete values fail fast without echoing a credential.
/// </summary>
public sealed class StartupConfigurationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_connection_string_names_the_setting_without_echoing_a_value(string? value)
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => StartupConfiguration.GetValidatedConnectionString(Build(value)));

        Assert.Contains(StartupConfiguration.ConnectionStringName, exception.Message, StringComparison.Ordinal);
        Assert.Contains(StartupConfiguration.EnvironmentVariableName, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Malformed_connection_string_is_rejected_as_invalid()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => StartupConfiguration.GetValidatedConnectionString(
                Build("Host=localhost;NotARealKeyword=1")));

        Assert.Contains("not a valid PostgreSQL connection string", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Malformed_connection_string_never_echoes_the_configured_value()
    {
        const string Secret = "super-secret-password";

        var exception = Assert.Throws<InvalidOperationException>(
            () => StartupConfiguration.GetValidatedConnectionString(
                Build($"Host=localhost;Password={Secret};NotARealKeyword=1")));

        Assert.DoesNotContain(Secret, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Connection_string_without_a_database_is_rejected()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => StartupConfiguration.GetValidatedConnectionString(
                Build("Host=localhost;Username=education")));

        Assert.Contains("must name a host and a database", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Valid_connection_string_is_returned_unchanged()
    {
        const string Value =
            "Host=localhost;Port=5432;Database=education_management;Username=education;Password=secret";

        Assert.Equal(Value, StartupConfiguration.GetValidatedConnectionString(Build(Value)));
    }

    private static IConfiguration Build(string? connectionString)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = connectionString,
            })
            .Build();
    }
}
