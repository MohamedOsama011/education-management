using EducationManagement.Modules.IdentityAccess.Application;
using EducationManagement.Modules.IdentityAccess.Domain;
using Xunit;

namespace EducationManagement.UnitTests.Auth;

/// <summary>Refresh-token state transitions and the approved revocation-reason set.</summary>
public sealed class RefreshTokenRotationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Issued_token_is_usable_until_expiry()
    {
        var token = Token(expires: Now.AddDays(7));
        Assert.True(token.IsUsable(Now));
        Assert.False(token.IsUsable(Now.AddDays(8)));
    }

    [Fact]
    public void Replaced_token_is_no_longer_usable_and_signals_reuse()
    {
        var token = Token(expires: Now.AddDays(7));
        token.ReplacedByTokenId = Guid.NewGuid();

        Assert.False(token.IsUsable(Now));
        Assert.True(token.IsReplaced);
    }

    [Fact]
    public void Revoked_token_is_no_longer_usable()
    {
        var token = Token(expires: Now.AddDays(7));
        token.RevokedAtUtc = Now;
        token.RevokedReason = RefreshTokenRevocationReasons.Logout;

        Assert.False(token.IsUsable(Now));
    }

    [Fact]
    public void Approved_revocation_reasons_are_exactly_the_contract_set()
    {
        Assert.Equal(
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Logout", "PasswordChanged", "ReuseDetected", "MembershipRevoked", "AdminRevoked",
            },
            RefreshTokenRevocationReasons.All);
    }

    [Fact]
    public void Contact_change_introduces_no_new_reason()
    {
        // The approved set contains no contact-change reason; contact flows must not revoke.
        Assert.DoesNotContain("ContactChanged", RefreshTokenRevocationReasons.All);
        Assert.Equal(5, RefreshTokenRevocationReasons.All.Count);
    }

    private static RefreshToken Token(DateTimeOffset expires) => new()
    {
        Id = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        TokenHash = RefreshTokenService.ComputeHash(RefreshTokenService.GenerateRawToken()),
        FamilyId = Guid.NewGuid(),
        IssuedAtUtc = Now,
        ExpiresAtUtc = expires,
    };
}
