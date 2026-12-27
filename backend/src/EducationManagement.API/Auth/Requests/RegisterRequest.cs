namespace EducationManagement.API.Auth.Requests;

/// <summary>Teacher registration request: email, phone, or both, plus password and tenant name.</summary>
public sealed record RegisterRequest(string? Email, string? Phone, string? Password, string? TenantName);
