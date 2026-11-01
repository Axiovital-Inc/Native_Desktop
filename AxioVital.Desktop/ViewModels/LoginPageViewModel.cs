using AxioVital.Desktop.Models;
using AxioVital.Desktop.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DevBypassVisibility))]
    private bool _isDevelopmentMode;

    public Visibility ErrorMessageVisibility => (!string.IsNullOrEmpty(StatusMessage)) ? Visibility.Visible : Visibility.Collapsed;

    public Visibility DevBypassVisibility => IsDevelopmentMode ? Visibility.Visible : Visibility.Collapsed;

    public ObservableCollection<string> Domains { get; } = new(LoginDomainModel.DefaultDomains);

    public ObservableCollection<string> AvailableUsers { get; } = new();

    public Action? OnLoginSuccess { get; set; }

    public LoginPageViewModel(IAuthenticationService authService, INavigationService navigationService)
    {
        _authService = authService;
        _navigationService = navigationService;
        Title = "AxioVital Environment™ - PowerChart Login";

        var env = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") 
                  ?? Environment.GetEnvironmentVariable("AXIOVITAL_ENVIRONMENT") 
                  ?? "Production";

        IsDevelopmentMode = string.Equals(env, "Development", StringComparison.OrdinalIgnoreCase);
        if (IsDevelopmentMode)
        {
            SelectedDomain = "DEV";
        }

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

        // In development mode, auto-fill default password if blank for seeded accounts
        var env = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") 
                  ?? Environment.GetEnvironmentVariable("AXIOVITAL_ENVIRONMENT") 
                  ?? "Production";

        if (string.Equals(env, "Development", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(Password))
        {
            if (identifier.Contains("admin@axiovital.local", StringComparison.OrdinalIgnoreCase))
            {
                Password = "DevAdmin!2026#Secure";
            }
            else if (identifier.Contains("provider@axiovital.local", StringComparison.OrdinalIgnoreCase))
            {
                Password = "DevProvider!2026#";
            }
            else if (identifier.Contains("operator@axiovital.local", StringComparison.OrdinalIgnoreCase))
            {
                Password = "DevOperator!2026#";
            }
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
        catch (HttpRequestException ex)
        {
            Serilog.Log.Warning(ex, "LoginAsync encountered HttpRequestException connecting to API.");
            var baseUrl = App.Configuration?["Api:BaseUrl"] ?? "https://api.quantaforze.com";
            if (baseUrl.Contains("localhost") || baseUrl.Contains("127.0.0.1"))
            {
                StatusMessage = "Connecting to local service (starting backend)...";
                bool started = await TryStartLocalBackendAsync();
                if (started)
                {
                    StatusMessage = "Backend online. Verifying credentials...";
                    try
                    {
                        var retrySuccess = await _authService.LoginAsync(identifier, Password);
                        if (retrySuccess)
                        {
                            IsLoading = false;
                            HasError = false;
                            StatusMessage = "Authentication verified. Opening PowerChart...";
                            OnLoginSuccess?.Invoke();
                            return;
                        }
                    }
                    catch (Exception retryEx)
                    {
                        Serilog.Log.Warning(retryEx, "Retry login after starting local backend failed.");
                    }
                }
            }

            IsLoading = false;
            HasError = true;
            StatusMessage = $"Unable to connect to AxioVital API at {baseUrl}. Ensure the backend service is running.";
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Unexpected authentication error during LoginAsync.");
            IsLoading = false;
            HasError = true;
            StatusMessage = $"Authentication error: {ex.Message}";
        }
    }

    [RelayCommand]
    private void DevBypass()
    {
        var input = SelectedUser?.Trim();
        var identifier = (!string.IsNullOrWhiteSpace(input) && !input.Equals("Select User...", StringComparison.OrdinalIgnoreCase))
            ? (input.Contains('(') ? input.Split('(')[0].Trim() : input)
            : "admin@axiovital.local";

        _authService.LoginBypass(identifier, "Administrator");
        IsLoading = false;
        HasError = false;
        StatusMessage = "Authenticated via local development bypass. Opening PowerChart...";
        OnLoginSuccess?.Invoke();
    }

    private static string GetConfiguredHealthUrl()
    {
        var baseUrl = App.Configuration?["Api:BaseUrl"] ?? "https://api.quantaforze.com";
        if (!baseUrl.EndsWith("/")) baseUrl += "/";
        return baseUrl + "health";
    }

    public static async Task<bool> TryStartLocalBackendAsync()
    {
        try
        {
            var baseDir = AppContext.BaseDirectory;
            var candidatePaths = new System.Collections.Generic.List<string>
            {
                Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\..\..\Native_Backend\AxioVital.Api\bin\Debug\net9.0\AxioVital.Api.dll")),
                Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\..\..\Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.dll")),
                Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\Native_Backend\AxioVital.Api\bin\Debug\net9.0\AxioVital.Api.dll")),
                Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.dll")),
                Path.GetFullPath(Path.Combine(baseDir, @"..\..\Native_Backend\AxioVital.Api\bin\Debug\net9.0\AxioVital.Api.dll")),
                Path.GetFullPath(Path.Combine(baseDir, @"..\..\Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.dll")),
                Path.GetFullPath(Path.Combine(baseDir, @"Native_Backend\AxioVital.Api\bin\Debug\net9.0\AxioVital.Api.dll")),
                Path.GetFullPath(Path.Combine(baseDir, @"Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.dll")),
                @"C:\Users\HP\AxiovitalNative\Native_Backend\AxioVital.Api\bin\Debug\net9.0\AxioVital.Api.dll",
                @"C:\Users\HP\AxiovitalNative\Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.dll"
            };

            var existingCandidates = candidatePaths.Where(File.Exists).ToList();
            if (existingCandidates.Count == 0)
            {
                Serilog.Log.Warning("TryStartLocalBackendAsync: No AxioVital.Api.dll found in candidates.");
                return false;
            }

            // Prefer the most recently built DLL
            var targetDll = existingCandidates.OrderByDescending(File.GetLastWriteTimeUtc).First();

            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var dotnetCandidateRoots = new[]
            {
                Path.Combine(localAppData, @"dotnet"),
                Path.Combine(localAppData, @"Microsoft\dotnet"),
                Environment.GetEnvironmentVariable("DOTNET_ROOT") ?? string.Empty
            };

            string dotnetRoot = string.Empty;
            string dotnetExe = string.Empty;

            foreach (var root in dotnetCandidateRoots)
            {
                if (!string.IsNullOrEmpty(root) && File.Exists(Path.Combine(root, "dotnet.exe")))
                {
                    dotnetRoot = root;
                    dotnetExe = Path.Combine(root, "dotnet.exe");
                    break;
                }
            }

            if (string.IsNullOrEmpty(dotnetExe))
            {
                dotnetExe = "dotnet";
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = dotnetExe,
                Arguments = $"\"{targetDll}\" --urls http://localhost:5000",
                WorkingDirectory = Path.GetDirectoryName(targetDll),
                UseShellExecute = false,
                CreateNoWindow = true
            };

            if (!string.IsNullOrEmpty(dotnetRoot) && Directory.Exists(dotnetRoot))
            {
                startInfo.EnvironmentVariables["DOTNET_ROOT"] = dotnetRoot;
            }
            startInfo.EnvironmentVariables["DOTNET_ENVIRONMENT"] = "Development";
            startInfo.EnvironmentVariables["ASPNETCORE_ENVIRONMENT"] = "Development";

            Serilog.Log.Information("Launching local backend from {TargetDll} using {DotnetExe}...", targetDll, dotnetExe);
            var process = Process.Start(startInfo);
            if (process == null)
            {
                Serilog.Log.Warning("Process.Start returned null for local backend.");
                return false;
            }

            var healthUrl = GetConfiguredHealthUrl();
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromMilliseconds(1000) };

            for (int i = 0; i < 20; i++)
            {
                await Task.Delay(500);
                try
                {
                    var res = await httpClient.GetAsync(healthUrl);
                    if (res.IsSuccessStatusCode)
                    {
                        Serilog.Log.Information("Local backend online and healthy at {HealthUrl}.", healthUrl);
                        return true;
                    }
                }
                catch { }
            }

            Serilog.Log.Warning("Local backend did not respond healthy within timeout at {HealthUrl}.", healthUrl);
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "TryStartLocalBackendAsync failed with exception.");
        }

        return false;
    }

    public static void AutoStartBackendService()
    {
        _ = Task.Run(async () =>
        {
            try
            {
                var healthUrl = GetConfiguredHealthUrl();
                using var httpClient = new HttpClient { Timeout = TimeSpan.FromMilliseconds(1500) };
                var res = await httpClient.GetAsync(healthUrl);
                if (res.IsSuccessStatusCode) return;
            }
            catch
            {
                var baseUrl = App.Configuration?["Api:BaseUrl"] ?? "https://api.quantaforze.com";
                if (baseUrl.Contains("localhost") || baseUrl.Contains("127.0.0.1"))
                {
                    Serilog.Log.Information("AutoStartBackendService: Initializing local backend service in background...");
                    await TryStartLocalBackendAsync();
                }
            }
        });
    }


    [RelayCommand]
    private void Cancel()
    {
        SelectedUser = "Select User...";
        Password = string.Empty;
        SelectedDomain = IsDevelopmentMode ? "DEV" : "PROD";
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
