namespace AxioVital.Desktop.Models.Contracts;

/// <summary>
/// Client request DTO to authenticate a user with email and password.
/// Matches the backend HTTP contract at api/v1/auth/login.
/// </summary>
public sealed class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
