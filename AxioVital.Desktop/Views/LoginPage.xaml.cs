using AxioVital.Desktop.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace AxioVital.Desktop.Views;

/// <summary>
/// Login screen page for AxioVital Millennium / PowerChart.
/// </summary>
public sealed partial class LoginPage : Page
{
    public LoginPageViewModel ViewModel { get; }

    public LoginPage()
    {
        this.InitializeComponent();

        // Resolve ViewModel from Dependency Injection
        ViewModel = App.Services.GetRequiredService<LoginPageViewModel>();
        this.DataContext = ViewModel;

        ViewModel.OnLoginSuccess = () =>
        {
            // Navigate to main application page (MainPage) upon successful login
            if (this.Frame != null)
            {
                this.Frame.Navigate(typeof(MainPage));
            }
        };

        this.Loaded += (s, e) =>
        {
            App.MainWindowInstance?.SetTitleBarTheme(true);
            UserInput?.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
        };
    }

    private void UserInput_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox cb && cb.SelectedItem is string selected && !string.IsNullOrWhiteSpace(selected))
        {
            if (ViewModel != null)
            {
                ViewModel.SelectedUser = selected;
                if (!selected.Equals("Select User...", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrEmpty(ViewModel.Password) && PasswordInput != null)
                    {
                        PasswordInput.Password = ViewModel.Password;
                    }
                    PasswordInput?.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
                }
            }
        }
    }

    private void PasswordInput_PasswordChanged(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        if (sender is PasswordBox pBox && ViewModel != null)
        {
            ViewModel.Password = pBox.Password;
        }
    }

    private void OnInputKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            if (sender is ComboBox cb && cb.IsEditable && !string.IsNullOrWhiteSpace(cb.Text))
            {
                ViewModel.SelectedUser = cb.Text.Trim();
            }

            if (ViewModel.LoginCommand.CanExecute(null))
            {
                ViewModel.LoginCommand.Execute(null);
            }
            e.Handled = true;
        }
    }

    private void OnMaintenanceButtonClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        App.MainWindowInstance?.ToggleMaintenanceConsole();
    }

    private void OnBackToWelcomeClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        if (this.Frame != null)
        {
            if (this.Frame.CanGoBack)
            {
                this.Frame.GoBack();
            }
            else
            {
                this.Frame.Navigate(typeof(WelcomePage));
            }
        }
    }
}
