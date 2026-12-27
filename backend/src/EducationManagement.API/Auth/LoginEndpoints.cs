using EducationManagement.API.Auth.Requests;
using EducationManagement.API.Auth.Responses;
using EducationManagement.API.Security;
using EducationManagement.BuildingBlocks.Errors;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.PlatformOperations.Contracts;
using EducationManagement.Modules.TenantWorkspace.Contracts;
using EducationManagement.Modules.TenantWorkspace.Domain;
using FluentValidation;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;

namespace EducationManagement.API.Auth;

/// <summary><c>POST /api/v1/auth/login</c>: uniform failures, tokens only on success.</summary>
public static class LoginEndpoints
{
    public static async Task<IResult> HandleAsync(
        LoginRequest request,
        IValidator<LoginRequest> validator,
        ILoginService loginService,
        IUserDirectory userDirectory,
        ITenantDirectory tenantDirectory,
        IAccessTokenService accessTokenService,
        IRefreshTokenService refreshTokenService,
        IAuditWriter auditWriter,
        IPostgresTransactionCoordinator coordinator,
        IAntiforgery antiforgery,
        AuthSecurityOptions options,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validation = await validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            throw new AuthProblemException(AuthErrorCodes.ValidationFailed);
        }

        var now = DateTimeOffset.UtcNow;
        var userAgent = httpContext.Request.Headers.UserAgent.ToString();
        var clientIp = AuditEventFactory.ClientIp(httpContext);

        var login = await coordinator.ExecuteAsync(async (_, token) =>
        {
            var verified = await loginService.VerifyLoginAsync(
                new LoginVerificationCommand(request.Identifier!, request.Password!, now), token).ConfigureAwait(false);

            var tenant = await tenantDirectory.GetByIdAsync(verified.Membership.TenantId, token).ConfigureAwait(false);
            if (tenant is null || string.Equals(tenant.AccessState, TenantAccessStates.Suspended, StringComparison.Ordinal))
            {
                throw new AuthProblemException(AuthErrorCodes.InvalidCredentials);
            }

            await userDirectory.TouchLastLoginAsync(verified.User.Id, now, token).ConfigureAwait(false);

            var accessToken = accessTokenService.CreateForUser(verified.User.Id, now);
            var refresh = await refreshTokenService.IssueNewFamilyAsync(
                verified.User.Id, now, clientIp, userAgent, token).ConfigureAwait(false);

            await auditWriter.WriteAsync(
                AuditEventFactory.Create(
                    httpContext, now, tenant.Id, verified.User.Id, verified.Membership.Id,
                    AuditActions.LoginSucceeded, "User", verified.User.Id),
                token).ConfigureAwait(false);

            return (Verified: verified, Tenant: tenant, AccessToken: accessToken, Refresh: refresh);
        }, cancellationToken).ConfigureAwait(false);

        // Cookies/tokens are emitted only after a committed, successful login.
        AuthCookieWriter.WriteRefreshCookie(httpContext, login.Refresh.RawToken, options);
        var csrfToken = AntiforgeryConfiguration.IssueRequestToken(httpContext, antiforgery);

        var response = new AuthSessionResponse(
            login.AccessToken.Token,
            login.AccessToken.ExpiresAtUtc,
            csrfToken,
            new UserSummaryResponse(login.Verified.User.Id, login.Verified.User.Email, login.Verified.User.Phone),
            new TenantSummaryResponse(
                login.Tenant.Id, login.Tenant.Name, login.Tenant.AccessState, login.Tenant.TimeZoneId, login.Tenant.DefaultLateGraceMinutes),
            new MembershipSummaryResponse(
                login.Verified.Membership.Id, login.Verified.Membership.MembershipType, login.Verified.Membership.Status, null));

        return Results.Ok(response);
    }
}
