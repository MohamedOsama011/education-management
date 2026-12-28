using EducationManagement.BuildingBlocks.Observability;
using Xunit;

namespace EducationManagement.UnitTests.Observability;

/// <summary>Redaction of passwords, hashes, tokens, cookies, CSRF, Authorization, and PII.</summary>
public sealed class SensitiveDataRedactionTests
{
    [Theory]
    [InlineData("password")]
    [InlineData("PasswordHash")]
    [InlineData("accessToken")]
    [InlineData("refresh_token")]
    [InlineData("Set-Cookie")]
    [InlineData("X-CSRF-TOKEN")]
    [InlineData("Authorization")]
    [InlineData("connectionString")]
    [InlineData("email")]
    [InlineData("phoneNumber")]
    public void Sensitive_keys_are_detected(string key)
    {
        Assert.True(SensitiveDataRedaction.IsSensitiveKey(key));
    }

    [Fact]
    public void Correlation_id_is_not_sensitive()
    {
        Assert.False(SensitiveDataRedaction.IsSensitiveKey("X-Correlation-ID"));
    }

    [Fact]
    public void Sensitive_headers_are_redacted()
    {
        Assert.Equal("[REDACTED]", SensitiveDataRedaction.RedactHeader("Authorization", "Bearer abc.def.ghi"));
        Assert.Equal("[REDACTED]", SensitiveDataRedaction.RedactHeader("Cookie", "em_refresh=secret"));
        Assert.Equal("[REDACTED]", SensitiveDataRedaction.RedactHeader("X-CSRF-TOKEN", "secret-token"));
    }

    [Fact]
    public void Json_payloads_have_secret_values_replaced()
    {
        var sanitized = SensitiveDataRedaction.SanitizeJson(
            "{\"password\":\"hunter2\",\"nested\":{\"token\":\"abc\",\"keep\":1},\"email\":\"a@b.co\"}");

        Assert.NotNull(sanitized);
        Assert.DoesNotContain("hunter2", sanitized, StringComparison.Ordinal);
        Assert.DoesNotContain("\"abc\"", sanitized, StringComparison.Ordinal);
        Assert.Contains("[REDACTED]", sanitized, StringComparison.Ordinal);
        Assert.Contains("\"keep\":1", sanitized, StringComparison.Ordinal);
    }

    [Fact]
    public void Email_and_phone_are_masked()
    {
        Assert.Equal("t***@example.com", SensitiveDataRedaction.RedactEmail("teacher@example.com"));
        Assert.Equal("***5678", SensitiveDataRedaction.RedactPhone("201012345678"));
        Assert.Equal("[REDACTED]", SensitiveDataRedaction.RedactEmail(null));
        Assert.Equal("[REDACTED]", SensitiveDataRedaction.RedactPhone("12"));
    }

    [Fact]
    public void Bearer_secrets_are_stripped_from_free_text()
    {
        var redacted = SensitiveDataRedaction.RedactFreeText("Authorization: Bearer abc.def.ghi was used");
        Assert.DoesNotContain("abc.def.ghi", redacted, StringComparison.Ordinal);
    }

    [Fact]
    public void Audit_correlation_bridge_reuses_valid_uuids_only()
    {
        var candidate = Guid.NewGuid();
        Assert.True(AuditCorrelation.TryParseUuid(candidate.ToString(), out var parsed));
        Assert.Equal(candidate, parsed);
        Assert.False(AuditCorrelation.TryParseUuid("not-a-uuid", out _));
        Assert.NotEqual(Guid.Empty, AuditCorrelation.ResolveUuid("not-a-uuid"));
    }
}
