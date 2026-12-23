using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using AxioVital.Application.Interfaces;
using AxioVital.Infrastructure.Api;
using AxioVital.Infrastructure.Security;
using AxioVital.Infrastructure.Services;
using AxioVital.App.ViewModels;

namespace AxioVital.App;

/// <summary>
/// Application entry point and DI host for native AxioVital desktop.
/// Implements staged startup lifecycle, deep diagnostic logging, and XAML exception guards.
/// </summary>
public partial class App : System.Windows.Application
{
    public static bool IsKioskMode { get; set; }
    public static IServiceProvider Services { get; private set; } = null!;
    public static IConfiguration Configuration { get; private set; } = null!;

    public App()
    {
        this.DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        string? logDir = null;

        try
        {
            // ==================== STAGE 1: DIAGNOSTIC LOGGING ====================
            logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AxioVital", "logs");
            Directory.CreateDirectory(logDir);
            var logPath = Path.Combine(logDir, "axiovital-desktop-.log");

            var env = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") 
                      ?? Environment.GetEnvironmentVariable("AXIOVITAL_ENVIRONMENT") 
                      ?? "Production";

            // ==================== STAGE 2: CONFIGURATION SETUP ====================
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

            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(Configuration)
                .WriteTo.File(logPath, rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14)
                .WriteTo.Console()
                .CreateLogger();

            // Evaluate Kiosk Mode flags
            var commandLineArgs = Environment.GetCommandLineArgs();
            bool disableKioskArg = Array.Exists(commandLineArgs, a => string.Equals(a, "--nokiosk", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "--dev", StringComparison.OrdinalIgnoreCase));
            bool kioskArg = Array.Exists(commandLineArgs, a => string.Equals(a, "--kiosk", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "-kiosk", StringComparison.OrdinalIgnoreCase));
            bool kioskConfig = Configuration.GetSection("Kiosk").GetValue<bool>("Enabled", false);
            bool kioskEnv = string.Equals(Environment.GetEnvironmentVariable("AXIOVITAL_KIOSK_MODE"), "true", StringComparison.OrdinalIgnoreCase);

            IsKioskMode = !disableKioskArg && (kioskArg || kioskEnv || kioskConfig);

            Log.Information("=== AxioVital Native Desktop Initializing ===");
            Log.Information("Runtime: .NET {Version} (OS: {OS})", Environment.Version, Environment.OSVersion);
            Log.Information("Environment: {Env}, KioskMode: {IsKioskMode}, BaseDirectory: {BaseDir}", env, IsKioskMode, AppContext.BaseDirectory);

            // ==================== STAGE 3: DEPENDENCY INJECTION ====================
            Log.Information("Configuring application services and dependency injection...");
            var services = new ServiceCollection();
            ConfigureServices(services);
            Services = services.BuildServiceProvider();

            // ==================== STAGE 4: WPF RESOURCE VALIDATION ====================
            Log.Information("Validating core XAML application resources and brushes...");
            ValidateCoreResources();

            // ==================== STAGE 5: MAIN WINDOW CONSTRUCTION ====================
            Log.Information("Instantiating MainWindow...");
            var mainWindow = new MainWindow();
            this.MainWindow = mainWindow;

            Log.Information("Displaying MainWindow...");
            mainWindow.Show();

            Log.Information("AxioVital Native desktop MainWindow displayed successfully.");
        }
        catch (Exception ex)
        {
            HandleStartupFailure(ex, logDir);
        }
    }

    private static void ValidateCoreResources()
    {
        // Verify key theme resources exist in Application.Current.Resources
        string[] requiredResources = { "BrandPrimaryBrush", "BrandPrimaryColor", "OutlineButtonStyle", "PrimaryButtonStyle" };
        foreach (var resKey in requiredResources)
        {
            var res = System.Windows.Application.Current.TryFindResource(resKey);
            if (res == null)
            {
                Log.Warning("Theme resource '{ResourceKey}' not found in Application.Current during pre-flight check.", resKey);
            }
        }
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(builder =>
        {
            builder.ClearProviders();
            builder.AddSerilog(Log.Logger);
        });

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

        // Application & Infrastructure Services
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IApiClient, ApiClient>();
        services.AddSingleton<IAuthenticationService, AuthenticationService>();
        services.AddSingleton<IPatientClientService, PatientClientService>();
        services.AddSingleton<IDocumentClientService, DocumentClientService>();
        services.AddSingleton<IAdminClientService, AdminClientService>();
        services.AddSingleton<IMaintenanceSecurityService, MaintenanceSecurityService>();

        // ViewModels
        services.AddTransient<WelcomeViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<MainShellViewModel>();
    }

    private void HandleStartupFailure(Exception ex, string? logDir)
    {
        string detailedDiagnostics = UnrollExceptionDetails(ex);

        try
        {
            Log.Fatal(ex, "Critical failure during AxioVital desktop startup:\n{Diagnostics}", detailedDiagnostics);
            Log.CloseAndFlush();
        }
        catch { }

        // Write standalone crash report if log directory is available
        if (!string.IsNullOrEmpty(logDir) && Directory.Exists(logDir))
        {
            try
            {
                string crashReportPath = Path.Combine(logDir, $"startup-crash-{DateTime.UtcNow:yyyyMMdd-HHmmss}.txt");
                File.WriteAllText(crashReportPath, detailedDiagnostics);
            }
            catch { }
        }

        string userMessage =
            "AxioVital encountered a critical startup error and cannot continue.\n\n" +
            $"{ex.Message}\n\n" +
            (ex.InnerException != null ? $"Cause: {ex.InnerException.Message}\n\n" : "") +
            "Detailed technical diagnostic log has been saved to:\n" +
            $"%LocalAppData%\\AxioVital\\logs\\\n\n" +
            "Please contact clinical IT support or consult the engineering log.";

        System.Windows.MessageBox.Show(userMessage, "AxioVital Startup Critical Error", MessageBoxButton.OK, MessageBoxImage.Error);

        Shutdown(1);
    }

    private static string UnrollExceptionDetails(Exception rootEx)
    {
        var sb = new StringBuilder();
        sb.AppendLine("================================================================================");
        sb.AppendLine("           AXIOVITAL NATIVE DESKTOP STARTUP EXCEPTION REPORT                   ");
        sb.AppendLine("================================================================================");
        sb.AppendLine($"Timestamp (UTC) : {DateTime.UtcNow:O}");
        sb.AppendLine($"Operating System: {Environment.OSVersion}");
        sb.AppendLine($"CLR Version     : {Environment.Version}");
        sb.AppendLine($"Process Path    : {Environment.ProcessPath}");
        sb.AppendLine();

        int depth = 0;
        Exception? current = rootEx;
        while (current != null)
        {
            sb.AppendLine($"--- [Exception Level {depth}: {current.GetType().FullName}] ---");
            sb.AppendLine($"Message: {current.Message}");

            if (current is XamlParseException xamlEx)
            {
                sb.AppendLine($"XAML Line Number  : {xamlEx.LineNumber}");
                sb.AppendLine($"XAML Line Position: {xamlEx.LinePosition}");
                if (xamlEx.BaseUri != null)
                {
                    sb.AppendLine($"XAML Base URI     : {xamlEx.BaseUri}");
                }
                if (xamlEx.KeyContext != null)
                {
                    sb.AppendLine($"XAML Key Context  : {xamlEx.KeyContext}");
                }
            }

            if (current is ReflectionTypeLoadException refEx && refEx.LoaderExceptions != null)
            {
                sb.AppendLine("Assembly Loader Exceptions:");
                foreach (var loaderEx in refEx.LoaderExceptions)
                {
                    if (loaderEx != null)
                    {
                        sb.AppendLine($"  * [{loaderEx.GetType().Name}]: {loaderEx.Message}");
                    }
                }
            }

            if (!string.IsNullOrEmpty(current.StackTrace))
            {
                sb.AppendLine("Stack Trace:");
                sb.AppendLine(current.StackTrace);
            }

            sb.AppendLine();
            current = current.InnerException;
            depth++;
        }

        return sb.ToString();
    }

    private void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            Log.Error(e.Exception, "Unhandled UI dispatcher exception: {Message}", e.Exception.Message);
        }
        catch { }

        e.Handled = true;
        System.Windows.MessageBox.Show(
            $"An unexpected error occurred:\n{e.Exception.Message}\n\nThe operation was cancelled to protect clinical session integrity.",
            "AxioVital Application Warning",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }

    private void OnAppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            try
            {
                Log.Fatal(ex, "Fatal AppDomain unhandled exception (IsTerminating={IsTerminating})", e.IsTerminating);
                Log.CloseAndFlush();
            }
            catch { }
        }
    }
}
