using EducationManagement.API.Auth.Requests;
using EducationManagement.API.Security;
using EducationManagement.BuildingBlocks.Errors;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.PlatformOperations.Contracts;
using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace EducationManagement.API.Auth;

/// <summary><c>POST /api/v1/auth/password/change</c>: Bearer + active Tenant context; no CSRF.</summary>
public static class PasswordEndpoints
{
    public static async Task<IResult> HandleAsync(
        ChangePasswordRequest request,
        IValidator<ChangePasswordRequest> validator,
        IPasswordChangeService passwordChangeService,
        IAuditWriter auditWriter,
        IPostgresTransactionCoordinator coordinator,
        AuthSecurityOptions options,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var context = TenantContext.Require(httpContext);
        var validation = await validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            throw new AuthProblemException(AuthErrorCodes.ValidationFailed);
        }

        var now = DateTimeOffset.UtcNow;
        await coordinator.ExecuteAsync(async (_, token) =>
        {
            await passwordChangeService.ChangePasswordAsync(
                context.UserId, request.CurrentPassword!, request.NewPassword!, now, token).ConfigureAwait(false);
            await auditWriter.WriteAsync(
                AuditEventFactory.Create(
                    httpContext, now, context.TenantId, context.UserId, context.MembershipId,
                    AuditActions.PasswordChanged, "User", context.UserId),
                token).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);

        AuthCookieWriter.ClearRefreshCookie(httpContext, options);
        return Results.NoContent();
    }
}
