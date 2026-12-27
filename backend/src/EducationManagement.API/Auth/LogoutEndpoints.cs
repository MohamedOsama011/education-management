using EducationManagement.API.Security;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.PlatformOperations.Contracts;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;

namespace EducationManagement.API.Auth;

/// <summary>
/// <c>POST /api/v1/auth/logout</c>: CSRF required before state change; valid presented family is
/// revoked with <c>Logout</c>; every other case is a safe idempotent 204 with cookie cleared.
/// </summary>
public static class LogoutEndpoints
{
    public static async Task<IResult> HandleAsync(
        IRefreshTokenService refreshTokenService,
        IMembershipDirectory membershipDirectory,
        IAuditWriter auditWriter,
        IPostgresTransactionCoordinator coordinator,
        IAntiforgery antiforgery,
        AuthSecurityOptions options,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        await AntiforgeryConfiguration.ValidateAsync(httpContext, antiforgery).ConfigureAwait(false);

        var rawToken = AuthCookieWriter.ReadRefreshToken(httpContext, options);
        var now = DateTimeOffset.UtcNow;

        await coordinator.ExecuteAsync(async (_, token) =>
        {
            var revocation = await refreshTokenService.RevokePresentedAsync(rawToken, now, token).ConfigureAwait(false);
            if (revocation.RevokedActiveToken && revocation.UserId is { } userId)
            {
                var membership = await membershipDirectory.GetActiveByUserIdAsync(userId, token).ConfigureAwait(false);
                await auditWriter.WriteAsync(
                    AuditEventFactory.Create(
                        httpContext, now, membership?.TenantId, userId, membership?.Id,
                        AuditActions.Logout, "RefreshToken", revocation.FamilyId, reason: "Logout"),
                    token).ConfigureAwait(false);
            }
        }, cancellationToken).ConfigureAwait(false);

        AuthCookieWriter.ClearRefreshCookie(httpContext, options);
        return Results.NoContent();
    }
}
