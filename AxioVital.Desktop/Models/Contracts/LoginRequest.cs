namespace AxioVital.Desktop.Models.Contracts;

/// <summary>
/// Client request DTO to authenticate a user with email and password.
/// Matches the backend HTTP contract at api/v1/auth/login.
/// </summary>
public sealed class LoginRequest
{
    public string? Identifier { get; set; }
    public string? Email { get; set; }
    public string Password { get; set; } = string.Empty;
}
