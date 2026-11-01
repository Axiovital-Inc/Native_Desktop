using AxioVital.Desktop.Services;
using AxioVital.Desktop.ViewModels;
using AxioVital.Desktop.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Serilog;
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace AxioVital.Desktop;

/// <summary>
/// Application entry point. Configures DI, logging, and global exception handling.
/// </summary>
public partial class App : Application
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBox(IntPtr hWnd, string text, string caption, uint type);

    private Window? _mainWindow;

    /// <summary>
    /// Indicates whether the application is running in dedicated healthcare kiosk/lockdown mode.
    /// In this mode, the window is enforced full-screen borderless, system hotkey escapes are suppressed,
    /// and normal window minimize/maximize/close actions are disabled.
    /// </summary>
    public static bool IsKioskMode { get; set; }

    /// <summary>
    /// Gets the active main window instance.
    /// </summary>
    public static MainWindow? MainWindowInstance { get; private set; }

    /// <summary>
    /// Gets the service provider for dependency injection.
    /// </summary>
    public static IServiceProvider Services { get; private set; } = null!;

    /// <summary>
    /// Gets the application configuration.
    /// </summary>
    public static IConfiguration Configuration { get; private set; } = null!;

    public App()
    {
        try
        {
            this.InitializeComponent();

            // Global unhandled exception handling
            this.UnhandledException += OnUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
            TaskScheduler.UnobservedTaskException += OnTaskSchedulerUnobservedTaskException;
        }
        catch (Exception ex)
        {
            ShowNativeError("App Constructor Error", ex.ToString());
            throw;
        }
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            // Build configuration supporting Development, Staging, and Production
#if !DEBUG
            // In release builds, default strictly to Production and only honor explicit AXIOVITAL_ENVIRONMENT
            var env = Environment.GetEnvironmentVariable("AXIOVITAL_ENVIRONMENT") ?? "Production";
#else
            var env = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") 
                      ?? Environment.GetEnvironmentVariable("AXIOVITAL_ENVIRONMENT") 
                      ?? "Production";
#endif

            var defaultSettings = new System.Collections.Generic.Dictionary<string, string?>
            {
                { "Api:BaseUrl", "https://api.quantaforze.com" },
                { "Api:TimeoutSeconds", "30" },
                { "Kiosk:Enabled", "false" },
                { "Serilog:MinimumLevel:Default", "Information" }
            };

            Configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddInMemoryCollection(defaultSettings)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .AddJsonFile($"appsettings.{env}.json", optional: true, reloadOnChange: true)
                .AddEnvironmentVariables("AXIOVITAL_")
                .Build();

            // Check command line arguments and environment variables for kiosk mode
            var commandLineArgs = Environment.GetCommandLineArgs();
            bool disableKioskArg = Array.Exists(commandLineArgs, a => string.Equals(a, "--nokiosk", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "--dev", StringComparison.OrdinalIgnoreCase));
            bool kioskArg = Array.Exists(commandLineArgs, a => string.Equals(a, "--kiosk", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "-kiosk", StringComparison.OrdinalIgnoreCase));
            bool kioskConfig = Configuration.GetSection("Kiosk").GetValue<bool>("Enabled", false);
            bool kioskEnv = string.Equals(Environment.GetEnvironmentVariable("AXIOVITAL_KIOSK_MODE"), "true", StringComparison.OrdinalIgnoreCase);

            // Kiosk mode is an in-app full-screen & keyboard escape lock.
            // It operates safely WITHOUT modifying Windows system policies or user registry.
            IsKioskMode = !disableKioskArg && (kioskArg || kioskEnv || kioskConfig);

            // Configure Serilog
            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(Configuration)
                .WriteTo.File(
                    Path.Combine(AppContext.BaseDirectory, "logs", "axiovital-desktop-.log"),
                    rollingInterval: Serilog.RollingInterval.Day,
                    retainedFileCountLimit: 14)
                .CreateLogger();

            Log.Information("AxioVital Desktop application starting up (KioskMode: {IsKioskMode})...", IsKioskMode);

            // Build DI container
            var services = new ServiceCollection();
            ConfigureServices(services);
            Services = services.BuildServiceProvider();

            // Launch main window
            var win = new MainWindow();
            _mainWindow = win;
            MainWindowInstance = win;
            _mainWindow.Activate();
            Log.Information("AxioVital Desktop main window activated successfully.");

            // If configured for local development, pre-warm or auto-start local backend service in background
            var configuredApiUrl = Configuration?["Api:BaseUrl"] ?? "";
            if (configuredApiUrl.Contains("localhost") || configuredApiUrl.Contains("127.0.0.1"))
            {
                LoginPageViewModel.AutoStartBackendService();
            }
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Critical failure during AxioVital Desktop startup.");
            Log.CloseAndFlush();
            ShowNativeError("Startup Critical Error", ex.ToString());
            throw;
        }
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Logging
        services.AddLogging(builder =>
        {
            builder.ClearProviders();
            builder.AddSerilog(Log.Logger);
        });

        // Configuration
        services.AddSingleton(Configuration);

        // HTTP Client for API communication
        services.AddHttpClient("AxioVitalApi", client =>
        {
            var apiBaseUrl = Configuration["Api:BaseUrl"] ?? "https://api.quantaforze.com";
            if (!apiBaseUrl.EndsWith("/"))
            {
                apiBaseUrl += "/";
            }
            client.BaseAddress = new Uri(apiBaseUrl);
            client.DefaultRequestHeaders.Add("Accept", "application/json");

            if (int.TryParse(Configuration["Api:TimeoutSeconds"], out var timeoutSec) && timeoutSec > 0)
            {
                client.Timeout = TimeSpan.FromSeconds(timeoutSec);
            }
            else
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            }
        });

        // Services
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IApiClient, ApiClient>();
        services.AddSingleton<IAuthenticationService, AuthenticationService>();
        services.AddSingleton<IPatientClientService, PatientClientService>();
        services.AddSingleton<IDocumentClientService, DocumentClientService>();
        services.AddSingleton<IAdminClientService, AdminClientService>();
        services.AddSingleton<IMaintenanceSecurityService, MaintenanceSecurityService>();
        services.AddSingleton<IBedClientService, BedClientService>();
        services.AddSingleton<IAppointmentClientService, AppointmentClientService>();
        services.AddSingleton<ICarePathwayClientService, CarePathwayClientService>();
        services.AddSingleton<IQualityMeasureClientService, QualityMeasureClientService>();

        // ViewModels
        services.AddTransient<MainViewModel>();
        services.AddTransient<HomeViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<LoginPageViewModel>();
        services.AddTransient<WelcomeViewModel>();
    }

    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        var ex = e.Exception;
        var details = ex == null ? "Unknown XAML Exception" :
            $"{ex.GetType().FullName} (0x{ex.HResult:X8}): {ex.Message}\n\nStack:\n{ex.StackTrace}\n\nInner: {ex.InnerException?.ToString()}";

        try
        {
            var crashPath = Path.Combine(AppContext.BaseDirectory, "startup_crash.log");
            File.WriteAllText(crashPath, $"{DateTime.UtcNow:O}\n{details}");
        }
        catch { }

        try
        {
            Log.Fatal(ex, "Unhandled XAML exception in AxioVital Desktop: {Details}", details);
            Log.CloseAndFlush();
        }
        catch { }

        ShowNativeError("Unhandled XAML Error", details);
        e.Handled = true;
    }

    private void OnAppDomainUnhandledException(object sender, System.UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            try
            {
                var crashPath = Path.Combine(AppContext.BaseDirectory, "startup_crash.log");
                File.WriteAllText(crashPath, $"{DateTime.UtcNow:O}\n{ex}");
            }
            catch { }

            try
            {
                Log.Fatal(ex, "Unhandled AppDomain exception in AxioVital Desktop");
                Log.CloseAndFlush();
            }
            catch { }

            ShowNativeError("Unhandled AppDomain Error", ex.ToString());
        }
    }

    private void OnTaskSchedulerUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unobserved Task Exception in AxioVital Desktop");
        e.SetObserved();
    }

    private static void ShowNativeError(string title, string message)
    {
        try
        {
            MessageBox(IntPtr.Zero, message, $"AxioVital Error: {title}", 0x00000010 | 0x00000000); // MB_ICONERROR
        }
        catch
        {
        }
    }


    public static string? FindRepoRoot()
    {
        var dir = AppContext.BaseDirectory;
        for (int i = 0; i < 6 && !string.IsNullOrEmpty(dir); i++)
        {
            if (File.Exists(Path.Combine(dir, "enable_axiovital_protected_mode.ps1")))
            {
                return dir;
            }
            var parent = Directory.GetParent(dir);
            dir = parent?.FullName;
        }

        if (Directory.Exists(@"C:\Users\HP\AxiovitalNative") &&
            File.Exists(@"C:\Users\HP\AxiovitalNative\enable_axiovital_protected_mode.ps1"))
        {
            return @"C:\Users\HP\AxiovitalNative";
        }

        return null;
    }
}
