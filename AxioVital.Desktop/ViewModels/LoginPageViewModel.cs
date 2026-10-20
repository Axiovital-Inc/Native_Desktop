using AxioVital.Desktop.Models;
using AxioVital.Desktop.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using System;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Threading.Tasks;

namespace AxioVital.Desktop.ViewModels;

/// <summary>
/// View model for AxioVital Millennium / PowerChart login screen.
/// Authenticates against authoritative backend AxioVital API using secure JWT + Argon2id credentials.
/// Completely eliminates silent local bypasses in all environments.
/// </summary>
public partial class LoginPageViewModel : ViewModelBase
{
    private readonly IAuthenticationService _authService;
    private readonly INavigationService _navigationService;

    [ObservableProperty]
    private string _selectedUser = "Select User...";

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _selectedDomain = "PROD";

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErrorMessageVisibility))]
    private bool _hasError;

    [ObservableProperty]
    private bool _isLoading;

    public Visibility ErrorMessageVisibility => (!string.IsNullOrEmpty(StatusMessage)) ? Visibility.Visible : Visibility.Collapsed;

    public ObservableCollection<string> Domains { get; } = new(LoginDomainModel.DefaultDomains);

    public ObservableCollection<string> AvailableUsers { get; } = new();

    public Action? OnLoginSuccess { get; set; }

    public LoginPageViewModel(IAuthenticationService authService, INavigationService navigationService)
    {
        _authService = authService;
        _navigationService = navigationService;
        Title = "AxioVital Environment™ - PowerChart Login";

        InitializeAvailableUsers();
    }

    private void InitializeAvailableUsers()
    {
        AvailableUsers.Clear();
        AvailableUsers.Add("Select User...");

        var env = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") 
                  ?? Environment.GetEnvironmentVariable("AXIOVITAL_ENVIRONMENT") 
                  ?? "Production";

        if (string.Equals(env, "Development", StringComparison.OrdinalIgnoreCase))
        {
            // Development mode: expose real seeded development accounts
            AvailableUsers.Add("admin@axiovital.local (System Administrator)");
            AvailableUsers.Add("provider@axiovital.local (Dr. Alex Vance - Physician)");
            AvailableUsers.Add("operator@axiovital.local (Clinical Operator)");
        }
    }

    partial void OnSelectedUserChanged(string value)
    {
        var env = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") 
                  ?? Environment.GetEnvironmentVariable("AXIOVITAL_ENVIRONMENT") 
                  ?? "Production";

        // In development mode, auto-fill standard seed credentials when selecting from the dropdown
        if (string.Equals(env, "Development", StringComparison.OrdinalIgnoreCase))
        {
            if (value.Contains("admin@axiovital.local", StringComparison.OrdinalIgnoreCase))
            {
                Password = "DevAdmin!2026#Secure";
            }
            else if (value.Contains("provider@axiovital.local", StringComparison.OrdinalIgnoreCase))
            {
                Password = "DevProvider!2026#";
            }
            else if (value.Contains("operator@axiovital.local", StringComparison.OrdinalIgnoreCase))
            {
                Password = "DevOperator!2026#";
            }
        }
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        var input = SelectedUser?.Trim();

        if (string.IsNullOrWhiteSpace(input) || input.Equals("Select User...", StringComparison.OrdinalIgnoreCase))
        {
            HasError = true;
            StatusMessage = "Please enter or select a user name.";
            return;
        }

        // Clean identifier (strip label in parentheses if selected from dev list e.g. "admin@axiovital.local (...)")
        var identifier = input;
        if (input.Contains('('))
        {
            identifier = input.Split('(')[0].Trim();
        }

        if (string.IsNullOrWhiteSpace(Password))
        {
            HasError = true;
            StatusMessage = "Password is required.";
            return;
        }

        IsLoading = true;
        HasError = false;
        StatusMessage = $"Authenticating with AxioVital API as {identifier}...";

        try
        {
            var success = await _authService.LoginAsync(identifier, Password);

            if (success)
            {
                IsLoading = false;
                HasError = false;
                StatusMessage = "Authentication verified. Opening PowerChart...";
                OnLoginSuccess?.Invoke();
            }
            else
            {
                IsLoading = false;
                HasError = true;
                StatusMessage = "Invalid credentials. Please verify your email/username and password.";
            }
        }
        catch (HttpRequestException)
        {
            IsLoading = false;
            HasError = true;
            var baseUrl = App.Configuration?["Api:BaseUrl"] ?? "API endpoint";
            StatusMessage = $"Unable to connect to AxioVital API at {baseUrl}. Ensure the backend service is running.";
        }
        catch (Exception ex)
        {
            IsLoading = false;
            HasError = true;
            StatusMessage = $"Authentication error: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        SelectedUser = "Select User...";
        Password = string.Empty;
        SelectedDomain = "PROD";
        HasError = false;
        StatusMessage = string.Empty;
        IsLoading = false;
    }

    public void NotifySessionExpired()
    {
        HasError = true;
        StatusMessage = "Session expired or access revoked. Please log in again.";
        Password = string.Empty;
    }
}
