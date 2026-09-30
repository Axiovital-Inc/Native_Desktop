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
    bool HasPermission(string permission);
    bool HasRole(string role);
    void Logout();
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
}
