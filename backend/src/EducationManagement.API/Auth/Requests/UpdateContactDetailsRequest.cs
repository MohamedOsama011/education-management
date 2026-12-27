namespace EducationManagement.API.Account.Requests;

/// <summary>Authenticated contact-details change; omitted fields are unchanged.</summary>
public sealed record UpdateContactDetailsRequest(string? CurrentPassword, string? Email, string? Phone);
