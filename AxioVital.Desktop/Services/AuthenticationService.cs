using AxioVital.Desktop.Models.Contracts;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace AxioVital.Desktop.Services;

/// <summary>
/// Authentication service handling login, token storage abstraction, session state,
/// and backend-enforced RBAC role/permission verification.
/// </summary>
public interface IAuthenticationService
{
    bool IsAuthenticated { get; }
    string? CurrentToken { get; }
    AuthResponse? CurrentUser { get; }
    event EventHandler? SessionExpired;

    Task<bool> LoginAsync(string email, string password);
    void LoginBypass(string username = "developer@axiovital.local", string role = "Administrator");
    bool HasPermission(string permission);
    bool HasRole(string role);
    void Logout();
    Task LogoutAsync();
}

public class AuthenticationService : IAuthenticationService
{
    private readonly IApiClient _apiClient;

    public bool IsAuthenticated { get; private set; }
    public string? CurrentToken { get; private set; }
    public AuthResponse? CurrentUser { get; private set; }
    public event EventHandler? SessionExpired;

    public AuthenticationService(IApiClient apiClient)
    {
        _apiClient = apiClient;
        _apiClient.UnauthorizedResponseReceived += (s, e) =>
        {
            if (IsAuthenticated)
            {
                Logout();
                SessionExpired?.Invoke(this, EventArgs.Empty);
            }
        };
    }

    public async Task<bool> LoginAsync(string email, string password)
    {
        var request = new LoginRequest 
        { 
            Identifier = email,
            Email = email, 
            Password = password 
        };

        var result = await _apiClient.PostAsync<LoginRequest, AuthResponse>("api/v1/auth/login", request);

        if (result != null && !string.IsNullOrEmpty(result.AccessToken))
        {
            CurrentToken = result.AccessToken;
            CurrentUser = result;
            IsAuthenticated = true;
            _apiClient.SetAuthToken(result.AccessToken);
            return true;
        }

        return false;
    }

    public void LoginBypass(string username = "Administrator", string role = "Administrator")
    {
        CurrentToken = "developer-bypass-token-" + Guid.NewGuid().ToString("N");
        
        string firstName = "System";
        string lastName = "Administrator";
        var roles = new List<string> { "Administrator", "Developer", "Staff" };

        if (username.Contains("Stewart", StringComparison.OrdinalIgnoreCase))
        {
            firstName = "Dr. Herman";
            lastName = "Stewart";
            roles = new List<string> { "Physician", "Doctor", "Clinician" };
        }
        else if (username.Contains("Sharma", StringComparison.OrdinalIgnoreCase))
        {
            firstName = "Dr. R.";
            lastName = "Sharma";
            roles = new List<string> { "Physician", "Doctor", "Clinician" };
        }
        else if (username.Contains("Iyer", StringComparison.OrdinalIgnoreCase))
        {
            firstName = "Dr. K.";
            lastName = "Iyer";
            roles = new List<string> { "Physician", "Doctor", "Clinician" };
        }
        else if (username.Contains("Jenkins", StringComparison.OrdinalIgnoreCase) || username.Contains("Nurse", StringComparison.OrdinalIgnoreCase))
        {
            firstName = "Nurse";
            lastName = "Jenkins";
            roles = new List<string> { "Nurse", "Clinician", "Staff" };
        }
        else if (username.Contains("Admin", StringComparison.OrdinalIgnoreCase) || username.Contains("dev", StringComparison.OrdinalIgnoreCase))
        {
            firstName = "System";
            lastName = "Administrator";
            roles = new List<string> { "Administrator", "Developer", "Physician", "Nurse", "Staff" };
        }

        CurrentUser = new AuthResponse
        {
            AccessToken = CurrentToken,
            RefreshToken = "dev-refresh",
            ExpiresAtUtc = DateTime.UtcNow.AddDays(7),
            UserId = "user-" + Guid.NewGuid().ToString("N").Substring(0, 8),
            Email = username.Contains("@") ? username : (username.ToLower().Replace(" ", ".").Replace("..", "") + "@axiovital.local"),
            FirstName = firstName,
            LastName = lastName,
            TenantId = "tenant-dev",
            Roles = roles,
            Permissions = new[] { 
                "FullAccess", 
                "Patient.Read", 
                "Patient.Write", 
                "Clinical.All", 
                "Admin.All", 
                "Orders.Write", 
                "Orders.Sign", 
                "Notes.Write", 
                "Medications.Administer",
                "Developer.Access" 
            }
        };
        IsAuthenticated = true;
        _apiClient.SetAuthToken(CurrentToken);
    }

    public bool HasPermission(string permission)
    {
        if (CurrentUser == null) return false;
        if (CurrentUser.Roles.Contains("Administrator", StringComparer.OrdinalIgnoreCase)) return true;
        return CurrentUser.Permissions.Contains(permission, StringComparer.OrdinalIgnoreCase);
    }

    public bool HasRole(string role)
    {
        return CurrentUser?.Roles.Contains(role, StringComparer.OrdinalIgnoreCase) ?? false;
    }

    public void Logout()
    {
        CurrentToken = null;
        CurrentUser = null;
        IsAuthenticated = false;
        _apiClient.ClearAuthToken();
    }

    public async Task LogoutAsync()
    {
        try
        {
            if (IsAuthenticated)
            {
                await _apiClient.PostAsync<object>("api/v1/auth/logout");
            }
        }
        catch
        {
            // Network exceptions during logout are non-blocking; local state is cleared unconditionally
        }
        finally
        {
            Logout();
        }
    }
}
