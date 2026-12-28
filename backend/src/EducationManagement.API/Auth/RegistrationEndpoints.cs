using EducationManagement.API.Auth.Requests;
using EducationManagement.API.Auth.Responses;
using EducationManagement.API.Auth.Validators;
using EducationManagement.BuildingBlocks.Errors;
using EducationManagement.BuildingBlocks.Observability;
using EducationManagement.Modules.IdentityAccess.Contracts;
using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace EducationManagement.API.Auth;

/// <summary><c>POST /api/v1/auth/register</c> handler (launch-gated; no tokens issued).</summary>
public static class RegistrationEndpoints
{
    public sealed record RegisterResponse(
        UserSummaryResponse User,
        TenantSummaryResponse Tenant,
        MembershipSummaryResponse Membership,
        SubscriptionResponse Subscription);

    public sealed record SubscriptionResponse(string Status, DateTimeOffset TrialStartsAtUtc, DateTimeOffset TrialEndsAtUtc);

    public static async Task<IResult> HandleAsync(
        RegisterRequest request,
        IValidator<RegisterRequest> validator,
        IUserIdentifierPolicy identifierPolicy,
        PublicRegistrationGate gate,
        TeacherSignupOrchestrator orchestrator,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Launch gate first: public registration is not exposed while disabled.
        gate.RequireEnabled();

        var validation = await validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            throw new AuthProblemException(AuthErrorCodes.ValidationFailed);
        }

        var identifiers = identifierPolicy.NormalizeRegistrationIdentifiers(request.Email, request.Phone);
        if (!identifiers.IsValid)
        {
            throw new AuthProblemException(AuthErrorCodes.ValidationFailed);
        }

        var now = DateTimeOffset.UtcNow;
        var result = await orchestrator.RegisterAsync(
            identifiers.Value!,
            request.Password!,
            request.TenantName!.Trim(),
            now,
            AuditCorrelation.GetOrCreate(httpContext),
            cancellationToken).ConfigureAwait(false);

        var response = new RegisterResponse(
            new UserSummaryResponse(result.User.User.Id, result.User.User.Email, result.User.User.Phone),
            new TenantSummaryResponse(
                result.Tenant.Id,
                result.Tenant.Name,
                result.Tenant.AccessState,
                result.Tenant.TimeZoneId,
                result.Tenant.DefaultLateGraceMinutes),
            new MembershipSummaryResponse(
                result.Membership.Id,
                result.Membership.MembershipType,
                result.Membership.Status,
                result.Membership.JoinedAtUtc),
            new SubscriptionResponse(
                result.Subscription.Status,
                result.Subscription.TrialStartsAtUtc,
                result.Subscription.TrialEndsAtUtc));

        return Results.Json(response, statusCode: StatusCodes.Status201Created);
    }
}
