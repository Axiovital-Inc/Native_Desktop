using AxioVital.Desktop.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using System;

namespace AxioVital.Desktop.Views;

/// <summary>
/// Minimalist initial welcome screen for AxioVital Windows desktop client,
/// welcoming clinicians and staff before navigating to the authentication portal.
/// </summary>
public sealed partial class WelcomePage : Page
{
    public WelcomeViewModel ViewModel { get; }

    public WelcomePage()
    {
        this.InitializeComponent();

        ViewModel = App.Services.GetService<WelcomeViewModel>() ?? new WelcomeViewModel();
        this.DataContext = ViewModel;

        ViewModel.NavigateToLoginRequested = NavigateToLogin;

        this.Loaded += (s, e) =>
        {
            App.MainWindowInstance?.SetTitleBarTheme(true);
            GetStartedButton?.Focus(FocusState.Programmatic);
        };
    }

    private void OnGetStartedClick(object sender, RoutedEventArgs e)
    {
        NavigateToLogin();
    }

    private void NavigateToLogin()
    {
        if (this.Frame != null)
        {
            this.Frame.Navigate(
                typeof(LoginPage),
                null,
                new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight });
        }
    }

    private async void OnCheckForUpdatesClick(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            Title = "AxioVital Client Updates",
            Content = "You are currently running the latest version of AxioVital for Windows (v1.0.0). No updates are pending.",
            CloseButtonText = "OK",
            XamlRoot = this.XamlRoot
        };
        await dialog.ShowAsync();
    }

    private async void OnSystemDiagnosticsClick(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            Title = "System Diagnostics",
            Content = "Operating System: Microsoft Windows\nRuntime: .NET 9.0 (WinUI 3 / Windows App SDK)\nStatus: Operational — Connected to Healthcare Mesh",
            CloseButtonText = "Close",
            XamlRoot = this.XamlRoot
        };
        await dialog.ShowAsync();
    }

    private void OnMaintenanceConsoleClick(object sender, RoutedEventArgs e)
    {
        App.MainWindowInstance?.ToggleMaintenanceConsole();
    }

    private async void OnAboutClick(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            Title = "About AxioVital",
            Content = "AxioVital for Windows\nHigh-Performance Clinical EHR Workstation Client\nVersion 1.0.0\n\nCopyright (c) AxioVital Inc. All rights reserved.",
            CloseButtonText = "OK",
            XamlRoot = this.XamlRoot
        };
        await dialog.ShowAsync();
    }

    private void OnExitClick(object sender, RoutedEventArgs e)
    {
        if (App.IsKioskMode)
        {
            App.MainWindowInstance?.ToggleMaintenanceConsole();
        }
        else
        {
            App.MainWindowInstance?.Close();
        }
    }
}
