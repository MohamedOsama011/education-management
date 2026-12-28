using System.IdentityModel.Tokens.Jwt;
using System.Text;
using EducationManagement.Modules.IdentityAccess.Application;
using EducationManagement.Modules.IdentityAccess.Contracts;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace EducationManagement.UnitTests.Auth;

/// <summary>Access/refresh token issuance policy: lifetimes, signature, hashing, families.</summary>
public sealed class TokenPolicyTests
{
    private const string SigningKey = "unit-test-only-signing-key-0123456789abcdef";

    [Fact]
    public void Access_token_validates_issuer_audience_signature_and_lifetime()
    {
        var service = new AccessTokenService(Options.Create(new JwtAccessTokenOptions
        {
            Issuer = "issuer-x",
            Audience = "audience-x",
            SigningKey = SigningKey,
            AccessTokenLifetimeMinutes = 15,
        }));
        var now = DateTimeOffset.UtcNow;
        var userId = Guid.NewGuid();

        var issued = service.CreateForUser(userId, now);

        Assert.Equal(now.AddMinutes(15), issued.ExpiresAtUtc);
        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(issued.Token, new TokenValidationParameters
        {
            ValidIssuer = "issuer-x",
            ValidAudience = "audience-x",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
        }, out var validated);
        Assert.IsType<JwtSecurityToken>(validated);
        var subject = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        Assert.Equal(userId.ToString(), subject);
        Assert.Null(principal.FindFirst("tenant_id"));
        Assert.Null(principal.FindFirst("TenantId"));
    }

    [Fact]
    public void Access_token_with_wrong_signature_is_rejected()
    {
        var service = new AccessTokenService(Options.Create(new JwtAccessTokenOptions
        {
            Issuer = "issuer-x",
            Audience = "audience-x",
            SigningKey = SigningKey,
            AccessTokenLifetimeMinutes = 15,
        }));
        var issued = service.CreateForUser(Guid.NewGuid(), DateTimeOffset.UtcNow);
        var handler = new JwtSecurityTokenHandler();

        Assert.ThrowsAny<SecurityTokenException>(() => handler.ValidateToken(
            issued.Token,
            new TokenValidationParameters
            {
                ValidIssuer = "issuer-x",
                ValidAudience = "audience-x",
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes("a-completely-different-signing-key-0123456789")),
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
            },
            out _));
    }

    [Fact]
    public void Refresh_raw_tokens_are_256bit_random_and_hash_deterministically()
    {
        var first = RefreshTokenService.GenerateRawToken();
        var second = RefreshTokenService.GenerateRawToken();

        Assert.NotEqual(first, second);
        // 32 random bytes base64url-encoded without padding is 43 characters.
        Assert.Equal(43, first.Length);
        Assert.Equal(RefreshTokenService.ComputeHash(first), RefreshTokenService.ComputeHash(first));
        Assert.Equal(64, RefreshTokenService.ComputeHash(first).Length);
        Assert.NotEqual(RefreshTokenService.ComputeHash(first), RefreshTokenService.ComputeHash(second));
    }
}
