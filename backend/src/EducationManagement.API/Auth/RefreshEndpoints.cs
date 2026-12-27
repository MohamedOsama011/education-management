using EducationManagement.API.Auth.Responses;
using EducationManagement.API.Security;
using EducationManagement.BuildingBlocks.Errors;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.PlatformOperations.Contracts;
using EducationManagement.Modules.TenantWorkspace.Contracts;
using EducationManagement.Modules.TenantWorkspace.Domain;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;

namespace EducationManagement.API.Auth;

/// <summary>
/// <c>POST /api/v1/auth/refresh</c>: CSRF validated before any state change; row-locked rotation;
/// reuse revokes the family; post-token eligibility failures are uniform and issue nothing.
/// </summary>
public static class RefreshEndpoints
{
    public sealed record RefreshResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAtUtc, string CsrfToken);

    public static async Task<IResult> HandleAsync(
        IRefreshTokenService refreshTokenService,
        IAccountEligibilityService eligibilityService,
        IMembershipDirectory membershipDirectory,
        ITenantDirectory tenantDirectory,
        IAccessTokenService accessTokenService,
        IAuditWriter auditWriter,
        IPostgresTransactionCoordinator coordinator,
        IAntiforgery antiforgery,
        AuthSecurityOptions options,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        await AntiforgeryConfiguration.ValidateAsync(httpContext, antiforgery).ConfigureAwait(false);

        var rawToken = AuthCookieWriter.ReadRefreshToken(httpContext, options);
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            AuthCookieWriter.ClearRefreshCookie(httpContext, options);
            throw new AuthProblemException(AuthErrorCodes.RefreshTokenInvalid);
        }

        var now = DateTimeOffset.UtcNow;
        var clientIp = AuditEventFactory.ClientIp(httpContext);
        var userAgent = httpContext.Request.Headers.UserAgent.ToString();

        var outcome = await coordinator.ExecuteAsync(async (_, token) =>
        {
            var rotation = await refreshTokenService.RotateAsync(rawToken, now, clientIp, userAgent, token).ConfigureAwait(false);
            return rotation.Outcome switch
            {
                RefreshRotationOutcome.Rotated => await CompleteRotationAsync(
                    rotation, eligibilityService, tenantDirectory, accessTokenService, now, token).ConfigureAwait(false),
                RefreshRotationOutcome.Reused => await CompleteReuseAsync(
                    rotation, membershipDirectory, auditWriter, httpContext, now, token).ConfigureAwait(false),
                _ => (Outcome: RefreshRotationOutcome.Invalid, Access: (IssuedAccessToken?)null, NewRawToken: (string?)null),
            };
        }, cancellationToken).ConfigureAwait(false);

        if (outcome.Outcome == RefreshRotationOutcome.Reused)
        {
            AuthCookieWriter.ClearRefreshCookie(httpContext, options);
            throw new AuthProblemException(AuthErrorCodes.RefreshTokenReused);
        }

        if (outcome.Outcome == RefreshRotationOutcome.Invalid || outcome.Access is null || outcome.NewRawToken is null)
        {
            AuthCookieWriter.ClearRefreshCookie(httpContext, options);
            throw new AuthProblemException(AuthErrorCodes.RefreshTokenInvalid);
        }

        AuthCookieWriter.WriteRefreshCookie(httpContext, outcome.NewRawToken, options);
        var csrfToken = AntiforgeryConfiguration.IssueRequestToken(httpContext, antiforgery);
        return Results.Ok(new RefreshResponse(outcome.Access.Token, outcome.Access.ExpiresAtUtc, csrfToken));
    }

    private static async Task<(RefreshRotationOutcome Outcome, IssuedAccessToken? Access, string? NewRawToken)> CompleteRotationAsync(
        RefreshRotationResult rotation,
        IAccountEligibilityService eligibilityService,
        ITenantDirectory tenantDirectory,
        IAccessTokenService accessTokenService,
        DateTimeOffset now,
        CancellationToken token)
    {
        var verified = await eligibilityService.RequireEligibleAsync(rotation.UserId!.Value, token).ConfigureAwait(false);
        var tenant = await tenantDirectory.GetByIdAsync(verified.Membership.TenantId, token).ConfigureAwait(false);
        if (tenant is null || string.Equals(tenant.AccessState, TenantAccessStates.Suspended, StringComparison.Ordinal))
        {
            // Rolling back the rotation transaction: no new tokens are issued.
            throw new AuthProblemException(AuthErrorCodes.InvalidCredentials);
        }

        var access = accessTokenService.CreateForUser(verified.User.Id, now);
        return (RefreshRotationOutcome.Rotated, access, rotation.NewRawToken);
    }

    private static async Task<(RefreshRotationOutcome Outcome, IssuedAccessToken? Access, string? NewRawToken)> CompleteReuseAsync(
        RefreshRotationResult rotation,
        IMembershipDirectory membershipDirectory,
        IAuditWriter auditWriter,
        HttpContext httpContext,
        DateTimeOffset now,
        CancellationToken token)
    {
        MembershipSummary? membership = null;
        if (rotation.UserId is { } userId)
        {
            membership = await membershipDirectory.GetActiveByUserIdAsync(userId, token).ConfigureAwait(false);
        }

        await auditWriter.WriteAsync(
            AuditEventFactory.Create(
                httpContext, now, membership?.TenantId, rotation.UserId, membership?.Id,
                AuditActions.RefreshTokenReuseDetected, "RefreshToken", rotation.FamilyId,
                reason: "ReuseDetected"),
            token).ConfigureAwait(false);

        return (RefreshRotationOutcome.Reused, null, null);
    }
}
