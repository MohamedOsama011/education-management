using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EducationManagement.Modules.IdentityAccess.Contracts;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EducationManagement.Modules.IdentityAccess.Application;

/// <summary>
/// Issues signed JWT access tokens (default 15 minutes) with <c>sub</c> = User id. No Tenant
/// authorization is embedded; Tenant context is resolved server-side on every request.
/// </summary>
public sealed class AccessTokenService(IOptions<JwtAccessTokenOptions> options) : IAccessTokenService
{
    public IssuedAccessToken CreateForUser(Guid userId, DateTimeOffset now)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Issuer)
            || string.IsNullOrWhiteSpace(settings.Audience)
            || string.IsNullOrEmpty(settings.SigningKey)
            || Encoding.UTF8.GetByteCount(settings.SigningKey) < 32)
        {
            throw new InvalidOperationException("JWT access-token settings are not configured.");
        }

        var expires = now.AddMinutes(settings.AccessTokenLifetimeMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId.ToString())]),
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
        };

        var handler = new JwtSecurityTokenHandler();
        var token = handler.CreateToken(descriptor);
        return new IssuedAccessToken(handler.WriteToken(token), expires);
    }
}
