using EducationManagement.API.Account.Requests;
using EducationManagement.API.Auth.Requests;
using FluentValidation;

namespace EducationManagement.API.Auth.Validators;

/// <summary>Presence/length validation for registration (identifier format is the policy's job).</summary>
public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(request => request.Password).NotEmpty();
        RuleFor(request => request.TenantName).NotEmpty().MaximumLength(200);
    }
}

/// <summary>Presence validation for login.</summary>
public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(request => request.Identifier).NotEmpty();
        RuleFor(request => request.Password).NotEmpty();
    }
}

/// <summary>Presence validation for password change.</summary>
public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(request => request.CurrentPassword).NotEmpty();
        RuleFor(request => request.NewPassword).NotEmpty();
    }
}

/// <summary>Presence validation for contact-details change.</summary>
public sealed class UpdateContactDetailsRequestValidator : AbstractValidator<UpdateContactDetailsRequest>
{
    public UpdateContactDetailsRequestValidator()
    {
        RuleFor(request => request.CurrentPassword).NotEmpty();
    }
}
