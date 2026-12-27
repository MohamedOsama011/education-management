namespace EducationManagement.Modules.IdentityAccess.Contracts;

/// <summary>A signed short-lived JWT access token and its expiry instant.</summary>
public sealed record IssuedAccessToken(string Token, DateTimeOffset ExpiresAtUtc);

/// <summary>
/// Issues short-lived signed JWT access tokens. The token subject is the User id; it carries no
/// authoritative Tenant authorization (Tenant context is always resolved server-side).
/// </summary>
public interface IAccessTokenService
{
    IssuedAccessToken CreateForUser(Guid userId, DateTimeOffset now);
}
