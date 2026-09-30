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
/// Authenticates against backend AxioVital API using secure JWT + Argon2id credentials.
/// </summary>
public partial class LoginPageViewModel : ViewModelBase
{
    private readonly IAuthenticationService _authService;
    private readonly INavigationService _navigationService;

    [ObservableProperty]
    private string _selectedUser = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _selectedDomain = "p115";

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErrorMessageVisibility))]
    private bool _hasError;

    [ObservableProperty]
    private bool _isLoading;

    public Visibility ErrorMessageVisibility => (!string.IsNullOrEmpty(StatusMessage)) ? Visibility.Visible : Visibility.Collapsed;

    public ObservableCollection<string> Domains { get; } = new(LoginDomainModel.DefaultDomains);

    public Action? OnLoginSuccess { get; set; }

    public LoginPageViewModel(IAuthenticationService authService, INavigationService navigationService)
    {
        _authService = authService;
        _navigationService = navigationService;
        Title = "AxioVital Millennium - PowerChart Login";
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        var username = SelectedUser?.Trim();

        if (string.IsNullOrWhiteSpace(username))
        {
            HasError = true;
            StatusMessage = "Please enter your User Name or Email.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Password))
        {
            HasError = true;
            StatusMessage = "Please enter your Password.";
            return;
        }

        IsLoading = true;
        HasError = false;
        StatusMessage = "Authenticating with AxioVital Clinical Services...";

        try
        {
            var success = await _authService.LoginAsync(username, Password);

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
                StatusMessage = "Authentication failed: Invalid credentials or account inactive.";
            }
        }
        catch (HttpRequestException)
        {
            IsLoading = false;
            HasError = true;
            StatusMessage = "Unable to connect to AxioVital API. Ensure backend service is running.";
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
        SelectedUser = string.Empty;
        Password = string.Empty;
        SelectedDomain = "p115";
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
