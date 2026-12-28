namespace EducationManagement.API.Auth.Requests;

/// <summary>Authenticated password-change request.</summary>
public sealed record ChangePasswordRequest(string? CurrentPassword, string? NewPassword);
