using System;
using System.Threading.Tasks;
using AxioVital.Application.Contracts;

namespace AxioVital.Application.Interfaces;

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
