using AxioVital.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;
using System.Diagnostics;
using System.Net.Http;
using System.Threading.Tasks;

namespace AxioVital.Desktop.Controls;

public sealed partial class MaintenanceConsoleOverlay : UserControl
{
    private readonly IMaintenanceSecurityService? _securityService;

    public event Action? DismissRequested;
    public event Action? RestartRequested;
    public event Action? ControlledExitRequested;

    public MaintenanceConsoleOverlay()
    {
        this.InitializeComponent();

        if (App.Services != null)
        {
            _securityService = App.Services.GetService<IMaintenanceSecurityService>();
        }
    }

    public void Show()
    {
        this.Visibility = Visibility.Visible;
        PasswordInput.Password = string.Empty;
        AuthErrorText.Visibility = Visibility.Collapsed;
        LockoutText.Visibility = Visibility.Collapsed;

        if (_securityService?.IsMaintenanceUnlocked == true)
        {
            ShowConsoleView();
        }
        else
        {
            ShowAuthView();
        }
    }

    public void Hide()
    {
        PasswordInput.Password = string.Empty;
        AuthErrorText.Visibility = Visibility.Collapsed;
        LockoutText.Visibility = Visibility.Collapsed;
        this.Visibility = Visibility.Collapsed;
        DismissRequested?.Invoke();
    }

    private void ShowAuthView()
    {
        AuthCard.Visibility = Visibility.Visible;
        ConsoleCard.Visibility = Visibility.Collapsed;
        PasswordInput.Password = string.Empty;
        PasswordInput.Focus(FocusState.Programmatic);

        if (_securityService?.IsLockedOut == true)
        {
            LockoutText.Visibility = Visibility.Visible;
            BtnAuthenticate.IsEnabled = false;
        }
        else
        {
            LockoutText.Visibility = Visibility.Collapsed;
            BtnAuthenticate.IsEnabled = true;
        }
    }

    private void ShowConsoleView()
    {
        AuthCard.Visibility = Visibility.Collapsed;
        ConsoleCard.Visibility = Visibility.Visible;

        // Populate Diagnostics
        try
        {
            var curProc = Process.GetCurrentProcess();
            TxtMachineName.Text = Environment.MachineName;
            TxtProcessId.Text = curProc.Id.ToString();
            TxtOsVersion.Text = Environment.OSVersion.VersionString;
            TxtDotNetVersion.Text = $".NET {Environment.Version}";
            TxtMemoryUsage.Text = $"{curProc.WorkingSet64 / (1024 * 1024)} MB";
            TxtUptime.Text = $"{DateTime.UtcNow - curProc.StartTime.ToUniversalTime():hh\\:mm\\:ss}";
            TxtKioskEnforced.Text = App.IsKioskMode ? "YES (LOCKED WORKSTATION)" : "NO (DEV / DESKTOP)";
            TxtApiBaseUrl.Text = App.Configuration?["Api:BaseUrl"] ?? "https://www.quantaforze.com";

            try
            {
                var primary = Microsoft.UI.Windowing.DisplayArea.Primary;
                if (primary != null)
                {
                    TxtDisplayInfo.Text = $"{primary.OuterBounds.Width} x {primary.OuterBounds.Height}";
                }
            }
            catch
            {
                TxtDisplayInfo.Text = "Standard Display";
            }
        }
        catch { }
    }

    private void OnAuthenticateClick(object sender, RoutedEventArgs e)
    {
        PerformAuthentication();
    }

    private void OnPasswordKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            PerformAuthentication();
            e.Handled = true;
        }
    }

    private void PerformAuthentication()
    {
        AuthErrorText.Visibility = Visibility.Collapsed;
        LockoutText.Visibility = Visibility.Collapsed;

        if (_securityService == null)
        {
            AuthErrorText.Text = "Security service is unavailable.";
            AuthErrorText.Visibility = Visibility.Visible;
            return;
        }

        if (_securityService.IsLockedOut)
        {
            LockoutText.Visibility = Visibility.Visible;
            BtnAuthenticate.IsEnabled = false;
            return;
        }

        string candidate = PasswordInput.Password;
        PasswordInput.Password = string.Empty;

        bool verified = _securityService.VerifyMaintenanceCredential(candidate);
        if (verified)
        {
            ShowConsoleView();
        }
        else
        {
            if (_securityService.IsLockedOut)
            {
                LockoutText.Visibility = Visibility.Visible;
                BtnAuthenticate.IsEnabled = false;
            }
            else
            {
                AuthErrorText.Text = $"Invalid maintenance credential. ({_securityService.FailedAttempts} failed attempts)";
                AuthErrorText.Visibility = Visibility.Visible;
            }
            PasswordInput.Focus(FocusState.Programmatic);
        }
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void OnLockClick(object sender, RoutedEventArgs e)
    {
        _securityService?.Lock();
        Hide();
    }

    private void OnRestartAppClick(object sender, RoutedEventArgs e)
    {
        RestartRequested?.Invoke();
    }

    private void OnControlledExitClick(object sender, RoutedEventArgs e)
    {
        ControlledExitRequested?.Invoke();
    }

    private async void OnTestBackendClick(object sender, RoutedEventArgs e)
    {
        TxtBackendStatus.Text = "Checking backend connectivity...";
        TxtBackendStatus.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 148, 163, 184));

        try
        {
            var baseUrl = App.Configuration?["Api:BaseUrl"] ?? "https://www.quantaforze.com";
            var healthUrl = baseUrl.TrimEnd('/') + "/health";

            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            var sw = Stopwatch.StartNew();
            var response = await client.GetAsync(healthUrl);
            sw.Stop();

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                TxtBackendStatus.Text = $"ONLINE: Status {response.StatusCode} ({content.Trim()}) in {sw.ElapsedMilliseconds} ms";
                TxtBackendStatus.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 52, 211, 153));
            }
            else
            {
                TxtBackendStatus.Text = $"WARNING: HTTP {(int)response.StatusCode} ({response.ReasonPhrase})";
                TxtBackendStatus.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 251, 146, 60));
            }
        }
        catch (Exception ex)
        {
            TxtBackendStatus.Text = $"OFFLINE: {ex.Message}";
            TxtBackendStatus.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 248, 113, 113));
        }
    }
}
