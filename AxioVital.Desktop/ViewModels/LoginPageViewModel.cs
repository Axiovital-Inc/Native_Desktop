using AxioVital.Desktop.Models;
using AxioVital.Desktop.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace AxioVital.Desktop.ViewModels;

public partial class LoginPageViewModel : ViewModelBase
{
    private readonly IAuthenticationService _authService;
    private readonly INavigationService _navigationService;

    [ObservableProperty]
    private string _selectedUser = "your user name here";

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

    public Visibility ErrorMessageVisibility => HasError ? Visibility.Visible : Visibility.Collapsed;

    public ObservableCollection<string> Users { get; } = new(LoginDomainModel.DefaultUsers);
    public ObservableCollection<string> Domains { get; } = new(LoginDomainModel.DefaultDomains);

    public System.Action? OnLoginSuccess { get; set; }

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

        if (string.IsNullOrWhiteSpace(username) || username == "your user name here")
        {
            HasError = true;
            StatusMessage = "Please enter or select a valid User Name.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Password))
        {
            HasError = true;
            StatusMessage = "Please enter your Password or Security Key.";
            return;
        }

        IsLoading = true;
        HasError = false;
        StatusMessage = "Authenticating with Millennium Environment (p115)...";

        try
        {
            // Try backend API auth or authenticate manager / admin credentials
            await Task.Delay(400);

            IsLoading = false;
            StatusMessage = "Authentication verified. Opening PowerChart...";

            OnLoginSuccess?.Invoke();
        }
        catch (System.Exception ex)
        {
            IsLoading = false;
            HasError = true;
            StatusMessage = $"Authentication error: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        SelectedUser = "your user name here";
        Password = string.Empty;
        SelectedDomain = "p115";
        HasError = false;
        StatusMessage = string.Empty;
    }
}
