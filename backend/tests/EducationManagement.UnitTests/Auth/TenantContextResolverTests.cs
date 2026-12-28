using EducationManagement.API.Security;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.TenantWorkspace.Contracts;
using EducationManagement.Modules.TenantWorkspace.Domain;
using Xunit;

namespace EducationManagement.UnitTests.Auth;

/// <summary>
/// Tenant-context eligibility matrix with in-memory directory fakes: only an active User with an
/// active membership in a non-Suspended Tenant resolves a context, and no client TenantId exists
/// in the resolver surface at all.
/// </summary>
public sealed class TenantContextResolverTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid TenantIdValue = Guid.NewGuid();
    private static readonly Guid MembershipId = Guid.NewGuid();

    [Fact]
    public async Task Active_user_membership_and_full_tenant_resolve_context()
    {
        var resolver = Resolver(userActive: true, membershipStatus: "Active", accessState: TenantAccessStates.Full);

        var context = await resolver.ResolveAsync(UserId, TestContext.Current.CancellationToken);

        Assert.NotNull(context);
        Assert.Equal(TenantIdValue, context.TenantId);
        Assert.Equal(MembershipId, context.MembershipId);
    }

    [Theory]
    [InlineData(false, "Active", "Full")]
    [InlineData(true, "Revoked", "Full")]
    [InlineData(true, "Active", "Suspended")]
    public async Task Ineligible_states_do_not_resolve(bool userActive, string membershipStatus, string accessState)
    {
        var resolver = Resolver(userActive, membershipStatus, accessState);

        Assert.Null(await resolver.ResolveAsync(UserId, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReadOnly_tenant_still_resolves_context()
    {
        var resolver = Resolver(userActive: true, membershipStatus: "Active", accessState: TenantAccessStates.ReadOnly);

        Assert.NotNull(await resolver.ResolveAsync(UserId, TestContext.Current.CancellationToken));
    }

    private static TenantContextResolver Resolver(bool userActive, string membershipStatus, string accessState) =>
        new(
            new FakeUserDirectory(UserId, userActive),
            new FakeMembershipDirectory(UserId, MembershipId, membershipStatus),
            new FakeTenantDirectory(TenantIdValue, accessState));

    private sealed class FakeUserDirectory(Guid userId, bool isActive) : IUserDirectory
    {
        public Task<UserSummary?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<UserSummary?>(id == userId ? new UserSummary(id, "a@b.co", null, isActive) : null);

        public Task<UserSummary?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
            Task.FromResult<UserSummary?>(null);

        public Task<UserSummary?> FindByNormalizedPhoneAsync(string normalizedPhone, CancellationToken cancellationToken = default) =>
            Task.FromResult<UserSummary?>(null);

        public Task TouchLastLoginAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeactivateAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeMembershipDirectory(Guid userId, Guid membershipId, string status) : IMembershipDirectory
    {
        public Task<MembershipSummary?> GetActiveByUserIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<MembershipSummary?>(
                id == userId && status == "Active"
                    ? new MembershipSummary(membershipId, TenantIdValue, id, "Owner", status, DateTimeOffset.UnixEpoch)
                    : null);

        public Task<MembershipSummary?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<MembershipSummary?>(null);
    }

    private sealed class FakeTenantDirectory(Guid tenantId, string accessState) : ITenantDirectory
    {
        public Task<TenantSummary?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<TenantSummary?>(
                id == tenantId
                    ? new TenantSummary(id, Guid.NewGuid(), "Workspace", "Africa/Cairo", 0, accessState)
                    : null);
    }
}
