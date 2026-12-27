using EducationManagement.API.Security;

namespace EducationManagement.API.Auth;

/// <summary>
/// Public-registration launch gate (<c>DEF-08</c> / <c>DEF-T06</c>): registration stays
/// unexposed until deployment explicitly enables it, attesting that the approved manual-recovery
/// SOP and an individually attributable Platform Admin/support operator identity are available.
/// The flag defaults to disabled and is never auto-enabled.
/// </summary>
public sealed class PublicRegistrationGate(AuthSecurityOptions options)
{
    public bool IsEnabled => options.PublicRegistration.Enabled;

    public void RequireEnabled()
    {
        if (!IsEnabled)
        {
            throw new global::EducationManagement.BuildingBlocks.Errors.AuthProblemException(
                global::EducationManagement.BuildingBlocks.Errors.AuthErrorCodes.ResourceNotFound);
        }
    }
}
