using System.Text.Json;
using EducationManagement.API.Account.Requests;
using EducationManagement.API.Auth;
using EducationManagement.API.Security;
using EducationManagement.BuildingBlocks.Errors;
using EducationManagement.BuildingBlocks.Observability;
using EducationManagement.BuildingBlocks.Persistence;
using EducationManagement.Modules.IdentityAccess.Contracts;
using EducationManagement.Modules.PlatformOperations.Contracts;
using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace EducationManagement.API.Account;

/// <summary>
/// <c>PATCH /api/v1/account/contact-details</c>: Bearer + active Tenant context, current password,
/// canonicalization/uniqueness, no OTP/verification, no new refresh-token revocation reason.
/// </summary>
public static class ContactDetailsEndpoints
{
    public sealed record ContactDetailsResponse(string? Email, string? Phone);

    public static async Task<IResult> HandleAsync(
        UpdateContactDetailsRequest request,
        IValidator<UpdateContactDetailsRequest> validator,
        IContactDetailsService contactDetailsService,
        IAuditWriter auditWriter,
        IPostgresTransactionCoordinator coordinator,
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
        var result = await coordinator.ExecuteAsync(async (_, token) =>
        {
            var changed = await contactDetailsService.ChangeContactDetailsAsync(
                new ContactChangeCommand(
                    context.UserId,
                    request.CurrentPassword!,
                    request.Email,
                    request.Phone,
                    EmailSupplied: request.Email is not null,
                    PhoneSupplied: request.Phone is not null,
                    now),
                token).ConfigureAwait(false);

            await auditWriter.WriteAsync(
                AuditEventFactory.Create(
                    httpContext, now, context.TenantId, context.UserId, context.MembershipId,
                    AuditActions.ContactChanged, "User", context.UserId,
                    beforeJson: MaskedPayload(changed.PreviousEmail, changed.PreviousPhone),
                    afterJson: MaskedPayload(changed.Email, changed.Phone)),
                token).ConfigureAwait(false);

            return changed;
        }, cancellationToken).ConfigureAwait(false);

        return Results.Ok(new ContactDetailsResponse(result.Email, result.Phone));
    }

    private static string MaskedPayload(string? email, string? phone) => JsonSerializer.Serialize(new
    {
        email = SensitiveDataRedaction.RedactEmail(email),
        phone = SensitiveDataRedaction.RedactPhone(phone),
    });
}
