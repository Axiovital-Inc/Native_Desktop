using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;

namespace AxioVital.Desktop.ViewModels;

/// <summary>
/// View model for the initial AxioVital Welcome / Onboarding screen.
/// </summary>
public partial class WelcomeViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _tagline = "The fastest way to access patient care";

    [ObservableProperty]
    private string _appVersion = "v1.0.0";

    public Action? NavigateToLoginRequested { get; set; }

    public WelcomeViewModel()
    {
        Title = "Welcome to AxioVital";
    }

    [RelayCommand]
    private void GetStarted()
    {
        NavigateToLoginRequested?.Invoke();
    }
}
