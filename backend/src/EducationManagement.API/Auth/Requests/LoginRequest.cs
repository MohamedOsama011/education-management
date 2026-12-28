namespace EducationManagement.API.Auth.Requests;

/// <summary>Login request with a single identifier (email when it contains <c>@</c>, else phone).</summary>
public sealed record LoginRequest(string? Identifier, string? Password);
