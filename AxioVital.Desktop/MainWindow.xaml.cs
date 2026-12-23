using AxioVital.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Windows.System;
using WinRT.Interop;

namespace AxioVital.Desktop;

/// <summary>
/// Main application window host with global keyboard hook for Ctrl+Q Quick Panel
/// and protected Ctrl+Shift+M Maintenance Console.
/// Uses SetWindowsHookEx with WH_KEYBOARD_LL for guaranteed interception from any page/control.
/// Enforces full-screen borderless presentation and blocks normal exit in dedicated kiosk mode.
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly IntPtr _hwnd;
    private IntPtr _keyboardHookId = IntPtr.Zero;
    private readonly LowLevelKeyboardProc _hookProc;

    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int VK_TAB = 0x09;
    private const int VK_SHIFT = 0x10;
    private const int VK_CONTROL = 0x11;
    private const int VK_MENU = 0x12; // Alt
    private const int VK_ESCAPE = 0x1B;
    private const int VK_K = 0x4B;
    private const int VK_M = 0x4D;
    private const int VK_Q = 0x51;
    private const int VK_LWIN = 0x5B;
    private const int VK_RWIN = 0x5C;
    private const int VK_APPS = 0x5D;
    private const int VK_F4 = 0x73;
    private const int VK_F9 = 0x78;
    private const int VK_F10 = 0x79;
    private const int VK_RETURN = 0x0D;
    private const int VK_SPACE = 0x20;
    private const int VK_F = 0x46;
    private const int VK_F1 = 0x70;
    private const int VK_F11 = 0x7A;

    private bool _maintenanceExitAllowed = false;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);
    private const int SM_CXSCREEN = 0;
    private const int SM_CYSCREEN = 1;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr FindWindow(string lpClassName, string? lpWindowName);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    private const int SW_HIDE = 0;
    private const int SW_SHOW = 5;

    private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_SHOWWINDOW = 0x0040;
    private const uint SWP_FRAMECHANGED = 0x0020;

    private const int GWL_STYLE = -16;
    private const int GWL_EXSTYLE = -20;
    private const int WS_CAPTION = 0x00C00000;
    private const int WS_THICKFRAME = 0x00040000;
    private const int WS_MINIMIZEBOX = 0x00020000;
    private const int WS_MAXIMIZEBOX = 0x00010000;
    private const int WS_SYSMENU = 0x00080000;
    private const int WS_EX_TOPMOST = 0x00000008;

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public int vkCode;
        public int scanCode;
        public int flags;
        public int time;
        public IntPtr dwExtraInfo;
    }

    public MainWindow()
    {
        this.InitializeComponent();

        _hwnd = WindowNative.GetWindowHandle(this);

        try
        {
            var iconPath = System.IO.Path.Combine(System.AppContext.BaseDirectory, "Assets", "app.ico");
            if (System.IO.File.Exists(iconPath))
            {
                this.AppWindow.SetIcon(iconPath);
            }
        }
        catch { }

        // Configure modern unified title bar (flush at screen top, matching Antigravity structure)
        try
        {
            this.ExtendsContentIntoTitleBar = true;
            SetTitleBarTheme(true);
        }
        catch { }

        // Install global low-level keyboard hook
        _hookProc = HookCallback;
        _keyboardHookId = SetHook(_hookProc);

        // Intercept normal close attempts in kiosk mode
        this.AppWindow.Closing += OnAppWindowClosing;

        // Wire Maintenance Overlay event dispatchers
        MaintenanceOverlay.RestartRequested += RestartApplication;
        MaintenanceOverlay.ControlledExitRequested += ControlledExit;

        // Cleanup hook and restore taskbar on window close
        this.Closed += (s, e) =>
        {
            if (_keyboardHookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_keyboardHookId);
                _keyboardHookId = IntPtr.Zero;
            }
            RestoreWindowsTaskbar();
        };

        // Launch initial view: AxioVital Welcome Screen
        RootFrame.Navigate(typeof(WelcomePage));

        // Wire session expiration handling to navigate back to LoginPage with notification
        var authService = App.Services.GetService<AxioVital.Desktop.Services.IAuthenticationService>();
        if (authService != null)
        {
            authService.SessionExpired += (s, e) =>
            {
                this.DispatcherQueue.TryEnqueue(() =>
                {
                    var loginVm = App.Services.GetService<AxioVital.Desktop.ViewModels.LoginPageViewModel>();
                    loginVm?.NotifySessionExpired();
                    RootFrame.Navigate(typeof(LoginPage));
                });
            };
        }

        // When running in enterprise kiosk mode, enforce locked full-screen borderless presentation
        if (App.IsKioskMode)
        {
            EnforceLockedFullScreen();

            this.Activated += (s, e) =>
            {
                if (App.IsKioskMode)
                {
                    EnforceLockedFullScreen();
                }
            };

            this.AppWindow.Changed += (s, e) =>
            {
                if (App.IsKioskMode && (e.DidPositionChange || e.DidSizeChange || e.DidPresenterChange))
                {
                    EnforceLockedFullScreen();
                }
            };
        }

        // Keep top ribbon and caption button visibility in sync with window presenter state
        this.AppWindow.Changed += (s, e) =>
        {
            if (e.DidPresenterChange)
            {
                if (this.AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen || App.IsKioskMode)
                {
                    HideTitleBarCaptionButtons();
                }
                else
                {
                    bool isDark = !(RootFrame?.Content is Views.MainPage);
                    SetTitleBarTheme(isDark);
                }
            }

            if (e.DidSizeChange || e.DidPresenterChange)
            {
                if (RootFrame?.Content is Views.MainPage mp)
                {
                    mp.UpdateTitleBarRightInset();
                }
            }
        };

        // Initialize Kiosk Mode Badge UI
        UpdateKioskBadgeUi();
    }

    public void NavigateTo(Type pageType)
    {
        RootFrame.Navigate(pageType);
        if (this.AppWindow?.Presenter.Kind == AppWindowPresenterKind.FullScreen || App.IsKioskMode)
        {
            HideTitleBarCaptionButtons();
        }
    }

    public void HideTitleBarCaptionButtons()
    {
        try
        {
            if (AppWindowTitleBar.IsCustomizationSupported() && this.AppWindow?.TitleBar != null)
            {
                var titleBar = this.AppWindow.TitleBar;
                titleBar.ButtonForegroundColor = Microsoft.UI.Colors.Transparent;
                titleBar.ButtonHoverForegroundColor = Microsoft.UI.Colors.Transparent;
                titleBar.ButtonPressedForegroundColor = Microsoft.UI.Colors.Transparent;
                titleBar.ButtonInactiveForegroundColor = Microsoft.UI.Colors.Transparent;
                titleBar.ButtonBackgroundColor = Microsoft.UI.Colors.Transparent;
                titleBar.ButtonHoverBackgroundColor = Microsoft.UI.Colors.Transparent;
                titleBar.ButtonPressedBackgroundColor = Microsoft.UI.Colors.Transparent;
                titleBar.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;
            }
        }
        catch { }
    }

    public void SetTitleBarTheme(bool isDarkTheme)
    {
        try
        {
            if (AppWindowTitleBar.IsCustomizationSupported() && this.AppWindow?.TitleBar != null)
            {
                if (this.AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen || App.IsKioskMode)
                {
                    HideTitleBarCaptionButtons();
                    return;
                }

                var titleBar = this.AppWindow.TitleBar;
                titleBar.ExtendsContentIntoTitleBar = true;
                titleBar.ButtonBackgroundColor = Microsoft.UI.Colors.Transparent;
                titleBar.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;

                if (isDarkTheme)
                {
                    titleBar.ButtonForegroundColor = Microsoft.UI.ColorHelper.FromArgb(255, 204, 204, 204);
                    titleBar.ButtonHoverBackgroundColor = Microsoft.UI.ColorHelper.FromArgb(255, 50, 50, 54);
                    titleBar.ButtonHoverForegroundColor = Microsoft.UI.Colors.White;
                    titleBar.ButtonPressedBackgroundColor = Microsoft.UI.ColorHelper.FromArgb(255, 35, 35, 38);
                    titleBar.ButtonPressedForegroundColor = Microsoft.UI.Colors.White;
                    titleBar.ButtonInactiveForegroundColor = Microsoft.UI.ColorHelper.FromArgb(255, 120, 120, 120);
                }
                else
                {
                    // Clean light theme caption buttons for white / #F2F3F5 navbar
                    titleBar.ButtonForegroundColor = Microsoft.UI.ColorHelper.FromArgb(255, 33, 37, 41);
                    titleBar.ButtonHoverBackgroundColor = Microsoft.UI.ColorHelper.FromArgb(255, 226, 230, 234);
                    titleBar.ButtonHoverForegroundColor = Microsoft.UI.Colors.Black;
                    titleBar.ButtonPressedBackgroundColor = Microsoft.UI.ColorHelper.FromArgb(255, 208, 212, 218);
                    titleBar.ButtonPressedForegroundColor = Microsoft.UI.Colors.Black;
                    titleBar.ButtonInactiveForegroundColor = Microsoft.UI.ColorHelper.FromArgb(255, 130, 135, 140);
                }
            }
        }
        catch { }
    }

    private void OnAppWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (App.IsKioskMode && !_maintenanceExitAllowed)
        {
            // Block unauthenticated exit attempts and prompt for maintenance credential
            args.Cancel = true;
            this.DispatcherQueue.TryEnqueue(() =>
            {
                MaintenanceOverlay.Show();
            });
        }
    }

    private IntPtr SetHook(LowLevelKeyboardProc proc)
    {
        using var curProcess = Process.GetCurrentProcess();
        var curModule = curProcess.MainModule;
        var moduleHandle = curModule != null ? GetModuleHandle(curModule.ModuleName!) : IntPtr.Zero;
        return SetWindowsHookEx(WH_KEYBOARD_LL, proc, moduleHandle, 0);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
        {
            var hookStruct = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);

            // 1. Intercept Ctrl+Shift+M for protected Maintenance Console FIRST
            if (hookStruct.vkCode == VK_M && (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0 && (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0)
            {
                this.DispatcherQueue.TryEnqueue(ToggleMaintenanceConsole);
                return (IntPtr)1; // Suppress keystroke
            }

            // 1b. Intercept Ctrl+Shift+K for temporary Kiosk Mode toggle
            if (hookStruct.vkCode == VK_K && (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0 && (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0)
            {
                this.DispatcherQueue.TryEnqueue(ToggleKioskMode);
                return (IntPtr)1; // Suppress keystroke
            }

            // 2. Comprehensive OS Escape Suppression in Dedicated Kiosk Mode
            if (App.IsKioskMode && !_maintenanceExitAllowed)
            {
                // Suppress Alt+Tab (Windows Task Switcher)
                if (hookStruct.vkCode == VK_TAB && (GetAsyncKeyState(VK_MENU) & 0x8000) != 0)
                {
                    return (IntPtr)1;
                }

                // Suppress Alt+Esc (Direct Window Switcher)
                if (hookStruct.vkCode == VK_ESCAPE && (GetAsyncKeyState(VK_MENU) & 0x8000) != 0)
                {
                    return (IntPtr)1;
                }

                // Suppress Alt+F4 (Window Close) and prompt for maintenance credential
                if (hookStruct.vkCode == VK_F4 && (GetAsyncKeyState(VK_MENU) & 0x8000) != 0)
                {
                    this.DispatcherQueue.TryEnqueue(() =>
                    {
                        MaintenanceOverlay.Show();
                    });
                    return (IntPtr)1;
                }

                // Suppress Windows Keys (Start menu, Win+D, Win+R, Win+E, Win+I, Win+X, Win+Tab)
                if (hookStruct.vkCode == VK_LWIN || hookStruct.vkCode == VK_RWIN || hookStruct.vkCode == VK_APPS)
                {
                    return (IntPtr)1;
                }

                // Suppress Ctrl+Esc (Classic Start Menu shortcut)
                if (hookStruct.vkCode == VK_ESCAPE && (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0)
                {
                    return (IntPtr)1;
                }

                // Suppress Ctrl+Shift+Esc (Task Manager shortcut)
                if (hookStruct.vkCode == VK_ESCAPE && (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0 && (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0)
                {
                    return (IntPtr)1;
                }

                // Suppress Alt+Space (Windows System Menu: Restore/Move/Size/Min/Max/Close)
                if (hookStruct.vkCode == VK_SPACE && (GetAsyncKeyState(VK_MENU) & 0x8000) != 0)
                {
                    return (IntPtr)1;
                }

                // Suppress Alt+Enter (Window/Fullscreen toggle)
                if (hookStruct.vkCode == VK_RETURN && (GetAsyncKeyState(VK_MENU) & 0x8000) != 0)
                {
                    return (IntPtr)1;
                }

                // Suppress F11 (Fullscreen toggle)
                if (hookStruct.vkCode == VK_F11)
                {
                    return (IntPtr)1;
                }

                // Suppress F1 (Windows / Browser Help popup)
                if (hookStruct.vkCode == VK_F1)
                {
                    return (IntPtr)1;
                }
            }

            // Only process application navigation when our window is foreground
            var foreground = GetForegroundWindow();
            GetWindowThreadProcessId(foreground, out uint foregroundPid);
            uint currentPid = (uint)Environment.ProcessId;
            bool isAppInForeground = foreground == _hwnd || (foregroundPid != 0 && foregroundPid == currentPid);
            if (isAppInForeground)
            {

                // 3. Intercept Ctrl+Space (or Space+Ctrl) for Global AxioVital Search
                bool isCtrlPressed = (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0 || (GetAsyncKeyState(0xA2) & 0x8000) != 0 || (GetAsyncKeyState(0xA3) & 0x8000) != 0;
                bool isSpacePressed = (GetAsyncKeyState(VK_SPACE) & 0x8000) != 0;
                if ((hookStruct.vkCode == VK_SPACE && isCtrlPressed) ||
                    ((hookStruct.vkCode == VK_CONTROL || hookStruct.vkCode == 0xA2 || hookStruct.vkCode == 0xA3) && isSpacePressed) ||
                    (hookStruct.vkCode == VK_F && isCtrlPressed))
                {
                    this.DispatcherQueue.TryEnqueue(() =>
                    {
                        FocusGlobalSearch();
                    });
                    return (IntPtr)1; // Suppress keystroke so a space character is not typed into previous input
                }

                // 3b. Intercept Ctrl+Q for Quick Panel
                if (hookStruct.vkCode == VK_Q && (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0)
                {
                    this.DispatcherQueue.TryEnqueue(() =>
                    {
                        if (RootFrame.Content is MainPage mainPage)
                        {
                            mainPage.ToggleQuickPanel();
                        }
                    });
                    return (IntPtr)1; // Suppress keystroke
                }
                else if (hookStruct.vkCode == VK_F9)
                {
                    this.DispatcherQueue.TryEnqueue(() =>
                    {
                        if (RootFrame.Content is MainPage mainPage)
                        {
                            mainPage.TogglePatientDetailsPopup();
                        }
                    });
                    return (IntPtr)1; // Suppress default action
                }
                else if (hookStruct.vkCode == VK_F10)
                {
                    this.DispatcherQueue.TryEnqueue(() =>
                    {
                        if (RootFrame.Content is MainPage mainPage)
                        {
                            mainPage.TogglePersonSearch();
                        }
                    });
                    return (IntPtr)1; // Suppress default Windows menu activation
                }
                else if (hookStruct.vkCode == VK_ESCAPE)
                {
                    this.DispatcherQueue.TryEnqueue(() =>
                    {
                        if (MaintenanceOverlay.Visibility == Visibility.Visible)
                        {
                            MaintenanceOverlay.Hide();
                            return;
                        }

                        if (RootFrame.Content is MainPage mainPage)
                        {
                            if (mainPage.IsMainLogoutConfirmOpen)
                            {
                                mainPage.CloseMainLogoutConfirmDialog();
                                return;
                            }
                            if (mainPage.IsPatientMedicationPopupOpen)
                            {
                                mainPage.ClosePatientMedicationPopup();
                                return;
                            }
                            if (mainPage.IsCarePathwaysOpen)
                            {
                                mainPage.CloseCarePathwaysView();
                                return;
                            }
                            if (mainPage.IsFileManagerOpen)
                            {
                                mainPage.CloseFileManagerView();
                                return;
                            }
                            if (mainPage.IsDeveloperPanelOpen)
                            {
                                mainPage.CloseDeveloperPanel();
                                return;
                            }
                            if (mainPage.IsPatientDetailsPopupOpen)
                            {
                                mainPage.ClosePatientDetailsPopup();
                                return;
                            }
                            if (mainPage.IsPersonSearchOpen)
                            {
                                mainPage.ClosePersonSearch();
                                return;
                            }
                            if (mainPage.IsQuickPanelOpen)
                            {
                                mainPage.CloseQuickPanel();
                                return;
                            }
                        }
                    });
                }
            }
        }

        return CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
    }

    public void ToggleMaintenanceConsole()
    {
        if (MaintenanceOverlay.Visibility == Visibility.Visible)
        {
            MaintenanceOverlay.Hide();
        }
        else
        {
            MaintenanceOverlay.Show();
        }
    }

    private void RestartApplication()
    {
        try
        {
            var processPath = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName;
            if (!string.IsNullOrEmpty(processPath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = processPath,
                    Arguments = App.IsKioskMode ? "--kiosk" : string.Empty,
                    UseShellExecute = true
                });
            }
        }
        catch { }

        _maintenanceExitAllowed = true;
        Environment.Exit(0);
    }

    private void ControlledExit()
    {
        _maintenanceExitAllowed = true;
        try
        {
            RestoreWindowsTaskbar();
            DisableKioskMode();
        }
        catch { }

        try
        {
            this.Close();
        }
        catch
        {
            Environment.Exit(0);
        }
    }

    public static void HideWindowsTaskbar()
    {
        try
        {
            IntPtr taskbar = FindWindow("Shell_TrayWnd", null);
            if (taskbar != IntPtr.Zero)
            {
                ShowWindow(taskbar, SW_HIDE);
            }

            IntPtr secTaskbar = FindWindow("Shell_SecondaryTrayWnd", null);
            if (secTaskbar != IntPtr.Zero)
            {
                ShowWindow(secTaskbar, SW_HIDE);
            }
        }
        catch { }
    }

    public static void RestoreWindowsTaskbar()
    {
        try
        {
            IntPtr taskbar = FindWindow("Shell_TrayWnd", null);
            if (taskbar != IntPtr.Zero)
            {
                ShowWindow(taskbar, SW_SHOW);
            }

            IntPtr secTaskbar = FindWindow("Shell_SecondaryTrayWnd", null);
            if (secTaskbar != IntPtr.Zero)
            {
                ShowWindow(secTaskbar, SW_SHOW);
            }
        }
        catch { }
    }

    private static void DisableKioskMode()
    {
        try
        {
            // 1. Direct registry rollback for immediate effect on current user session
            using (var winlogon = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\Winlogon", true))
            {
                winlogon?.DeleteValue("Shell", false);
            }

            using (var sysPolicies = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Policies\System", true))
            {
                sysPolicies?.DeleteValue("DisableTaskMgr", false);
                sysPolicies?.DeleteValue("DisableLockWorkstation", false);
                sysPolicies?.DeleteValue("DisableChangePassword", false);
            }

            using (var expPolicies = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", true))
            {
                if (expPolicies != null)
                {
                    Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", false);
                }
            }

            using (var cmdKey = Registry.CurrentUser.OpenSubKey(@"Software\Policies\Microsoft\Windows\System", true))
            {
                cmdKey?.DeleteValue("DisableCMD", false);
            }
        }
        catch { }

        try
        {
            // 2. Archive kiosk-config.json so supervisor knows kiosk mode was disabled by admin
            var kioskDir = @"C:\ProgramData\AxioVital\Kiosk";
            var configFile = Path.Combine(kioskDir, "kiosk-config.json");
            if (File.Exists(configFile))
            {
                var disabledFile = Path.Combine(kioskDir, $"kiosk-config-disabled-{DateTime.UtcNow:yyyyMMdd_HHmmss}.json");
                File.Move(configFile, disabledFile);
            }
        }
        catch { }

        try
        {
            // 3. Invoke disable_axiovital_protected_mode.ps1 for full system cleanup
            var repoDir = App.FindRepoRoot();
            if (!string.IsNullOrEmpty(repoDir))
            {
                var scriptPath = Path.Combine(repoDir, "disable_axiovital_protected_mode.ps1");
                if (File.Exists(scriptPath))
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\"",
                        UseShellExecute = true,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    Process.Start(psi);
                }
            }
        }
        catch { }

        try
        {
            // 4. Ensure Explorer.exe is running to restore standard desktop & taskbar
            if (Process.GetProcessesByName("explorer").Length == 0)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    UseShellExecute = true
                });
            }
        }
        catch { }
    }

    public void EnforceLockedFullScreen()
    {
        if (!App.IsKioskMode) return;

        try
        {
            // 1. Windows App SDK Presenter level: Enforce FullScreen, extend content into title bar
            if (this.AppWindow != null)
            {
                if (this.AppWindow.Presenter.Kind != AppWindowPresenterKind.FullScreen)
                {
                    this.AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
                }

                if (this.AppWindow.TitleBar != null)
                {
                    this.AppWindow.TitleBar.ExtendsContentIntoTitleBar = true;
                }
            }
        }
        catch { }

        try
        {
            // 2. Win32 Window Styles: Strip titlebar, window borders, minimize/maximize buttons, system menu
            int style = GetWindowLong(_hwnd, GWL_STYLE);
            style &= ~WS_CAPTION;
            style &= ~WS_THICKFRAME;
            style &= ~WS_MINIMIZEBOX;
            style &= ~WS_MAXIMIZEBOX;
            style &= ~WS_SYSMENU;
            SetWindowLong(_hwnd, GWL_STYLE, style);

            // 3. Win32 Extended Styles: Set HWND TopMost
            int exStyle = GetWindowLong(_hwnd, GWL_EXSTYLE);
            exStyle |= WS_EX_TOPMOST;
            SetWindowLong(_hwnd, GWL_EXSTYLE, exStyle);

            // 4. Pin to exact screen bounds (0, 0, screenWidth, screenHeight) covering the entire desktop
            int screenWidth = GetSystemMetrics(SM_CXSCREEN);
            int screenHeight = GetSystemMetrics(SM_CYSCREEN);

            if (screenWidth > 0 && screenHeight > 0)
            {
                SetWindowPos(_hwnd, HWND_TOPMOST, 0, 0, screenWidth, screenHeight, SWP_SHOWWINDOW | SWP_FRAMECHANGED);
            }

            // 5. Hide Windows Taskbar
            HideWindowsTaskbar();

            SetForegroundWindow(_hwnd);
        }
        catch { }
    }

    public void EnterFullScreen()
    {
        try
        {
            // 1. Completely hide caption buttons in WinUI 3 AppWindowTitleBar
            HideTitleBarCaptionButtons();

            // 2. Set AppWindow Presenter to FullScreen
            if (this.AppWindow != null && this.AppWindow.Presenter.Kind != AppWindowPresenterKind.FullScreen)
            {
                this.AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
            }

            // 3. Strip Win32 styles so Windows DWM does not draw caption buttons
            int style = GetWindowLong(_hwnd, GWL_STYLE);
            style &= ~WS_SYSMENU;
            style &= ~WS_MINIMIZEBOX;
            style &= ~WS_MAXIMIZEBOX;
            style &= ~WS_CAPTION;
            SetWindowLong(_hwnd, GWL_STYLE, style);
            SetWindowPos(_hwnd, IntPtr.Zero, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_FRAMECHANGED);

            // 4. Update active MainPage layout if present
            if (RootFrame?.Content is Views.MainPage mp)
            {
                if (!mp.IsPageFullScreen)
                {
                    mp.EnterPageFullScreen();
                }
                else
                {
                    mp.UpdateTitleBarRightInset();
                }
            }
        }
        catch { }
    }

    public void ExitFullScreen()
    {
        if (App.IsKioskMode)
        {
            SwitchToNormalMode();
            return;
        }

        try
        {
            // 1. Restore AppWindow Presenter to Default
            if (this.AppWindow != null && this.AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen)
            {
                this.AppWindow.SetPresenter(AppWindowPresenterKind.Default);
            }

            // 2. Restore Win32 styles
            int style = GetWindowLong(_hwnd, GWL_STYLE);
            style |= WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_CAPTION;
            SetWindowLong(_hwnd, GWL_STYLE, style);
            SetWindowPos(_hwnd, IntPtr.Zero, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_FRAMECHANGED);

            // 3. Restore caption button theme
            bool isDark = !(RootFrame?.Content is Views.MainPage);
            SetTitleBarTheme(isDark);

            // 4. Update active MainPage layout if present
            if (RootFrame?.Content is Views.MainPage mp)
            {
                if (mp.IsPageFullScreen)
                {
                    mp.ExitPageFullScreen();
                }
                else
                {
                    mp.UpdateTitleBarRightInset();
                }
            }
        }
        catch { }
    }

    public void ToggleFullScreen()
    {
        if (App.IsKioskMode)
        {
            ToggleKioskMode();
            return;
        }

        if (AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen)
        {
            ExitFullScreen();
        }
        else
        {
            EnterFullScreen();
        }
    }

    private void OnRootGridKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Escape)
        {
            if (MaintenanceOverlay.Visibility == Visibility.Visible)
            {
                MaintenanceOverlay.Hide();
                e.Handled = true;
                return;
            }

            if (RootFrame.Content is MainPage mainPage)
            {
                if (mainPage.IsMainLogoutConfirmOpen)
                {
                    mainPage.CloseMainLogoutConfirmDialog();
                    e.Handled = true;
                    return;
                }
                if (mainPage.IsPatientMedicationPopupOpen)
                {
                    mainPage.ClosePatientMedicationPopup();
                    e.Handled = true;
                    return;
                }
                if (mainPage.IsCarePathwaysOpen)
                {
                    mainPage.CloseCarePathwaysView();
                    e.Handled = true;
                    return;
                }
                if (mainPage.IsFileManagerOpen)
                {
                    mainPage.CloseFileManagerView();
                    e.Handled = true;
                    return;
                }
                if (mainPage.IsDeveloperPanelOpen)
                {
                    mainPage.CloseDeveloperPanel();
                    e.Handled = true;
                    return;
                }
                if (mainPage.IsPatientDetailsPopupOpen)
                {
                    mainPage.ClosePatientDetailsPopup();
                    e.Handled = true;
                    return;
                }
                if (mainPage.IsPersonSearchOpen)
                {
                    mainPage.ClosePersonSearch();
                    e.Handled = true;
                    return;
                }
                if (mainPage.IsQuickPanelOpen)
                {
                    mainPage.CloseQuickPanel();
                    e.Handled = true;
                    return;
                }
                if (mainPage.IsPageFullScreen)
                {
                    mainPage.ExitPageFullScreen();
                    e.Handled = true;
                    return;
                }
            }

            if (App.IsKioskMode)
            {
                // In enterprise kiosk mode, Escape closes popups but never leaves full-screen
                e.Handled = true;
                return;
            }

            ExitFullScreen();

            if (RootFrame.Content is MainPage mp)
            {
                mp.ExitPageFullScreen();
            }
        }
        else if (e.Key == VirtualKey.F9)
        {
            if (RootFrame.Content is MainPage mainPage)
            {
                mainPage.TogglePatientDetailsPopup();
                e.Handled = true;
            }
        }
        else if (e.Key == VirtualKey.F10)
        {
            if (RootFrame.Content is MainPage mainPage)
            {
                mainPage.TogglePersonSearch();
                e.Handled = true;
            }
        }
        else if (e.Key == VirtualKey.F11)
        {
            ToggleFullScreen();
            e.Handled = true;
        }
        else if ((e.Key == VirtualKey.Space || e.Key == VirtualKey.F) && Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down))
        {
            FocusGlobalSearch();
            e.Handled = true;
        }
        else if (e.Key == VirtualKey.Q && Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down))
        {
            if (RootFrame.Content is MainPage mainPage)
            {
                mainPage.ToggleQuickPanel();
                e.Handled = true;
            }
        }
    }

    public void FocusGlobalSearch()
    {
        try
        {
            if (MaintenanceOverlay != null && MaintenanceOverlay.Visibility == Visibility.Visible)
            {
                return;
            }

            if (RootFrame.Content is Views.MainPage mainPage)
            {
                mainPage.FocusSearchBox();
            }
            else if (RootFrame.Content is Views.FacilityTransferPage)
            {
                RootFrame.Navigate(typeof(Views.MainPage));
                if (RootFrame.Content is Views.MainPage mp)
                {
                    mp.FocusSearchBox();
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"FocusGlobalSearch error: {ex.Message}");
        }
    }

    #region Temporary Kiosk Mode Toggle & Controls

    public void ToggleKioskMode()
    {
        if (App.IsKioskMode)
        {
            SwitchToNormalMode();
        }
        else
        {
            SwitchToKioskMode();
        }
    }

    public void SwitchToNormalMode()
    {
        try
        {
            App.IsKioskMode = false;
            _maintenanceExitAllowed = true;

            RestoreWindowsTaskbar();

            // 1. Remove TopMost from extended style
            int exStyle = GetWindowLong(_hwnd, GWL_EXSTYLE);
            exStyle &= ~WS_EX_TOPMOST;
            SetWindowLong(_hwnd, GWL_EXSTYLE, exStyle);

            // 2. Restore standard window styles (caption, thick border, minimize, maximize, sysmenu)
            int style = GetWindowLong(_hwnd, GWL_STYLE);
            style |= WS_CAPTION | WS_THICKFRAME | WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_SYSMENU;
            SetWindowLong(_hwnd, GWL_STYLE, style);

            // 3. Set presenter to Default (overlapped window)
            if (this.AppWindow != null)
            {
                if (this.AppWindow.Presenter.Kind != AppWindowPresenterKind.Default)
                {
                    this.AppWindow.SetPresenter(AppWindowPresenterKind.Default);
                }

                // 4. Center window on screen with standard window dimensions
                int screenWidth = GetSystemMetrics(SM_CXSCREEN);
                int screenHeight = GetSystemMetrics(SM_CYSCREEN);
                int width = Math.Min(1440, (int)(screenWidth * 0.85));
                int height = Math.Min(900, (int)(screenHeight * 0.85));
                int x = Math.Max(0, (screenWidth - width) / 2);
                int y = Math.Max(0, (screenHeight - height) / 2);

                SetWindowPos(_hwnd, HWND_NOTOPMOST, x, y, width, height, SWP_SHOWWINDOW | SWP_FRAMECHANGED);
            }

            // 5. Restore title bar theme and caption buttons
            bool isDark = !(RootFrame?.Content is Views.MainPage);
            SetTitleBarTheme(isDark);

            // 6. Update active MainPage layout if present
            if (RootFrame?.Content is Views.MainPage mp)
            {
                mp.ExitPageFullScreen();
                mp.UpdateTitleBarRightInset();
            }

            UpdateKioskBadgeUi();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[KioskToggle] Error switching to normal mode: {ex.Message}");
        }
    }

    public void SwitchToKioskMode()
    {
        try
        {
            App.IsKioskMode = true;
            _maintenanceExitAllowed = false;

            EnforceLockedFullScreen();
            HideTitleBarCaptionButtons();

            if (RootFrame?.Content is Views.MainPage mp)
            {
                mp.UpdateTitleBarRightInset();
            }

            UpdateKioskBadgeUi();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[KioskToggle] Error switching to kiosk mode: {ex.Message}");
        }
    }

    public void UpdateKioskBadgeUi()
    {
        try
        {
            if (BtnExitKioskMode == null || KioskModeToggleText == null || KioskModeToggleIcon == null)
            {
                return;
            }

            if (App.IsKioskMode)
            {
                KioskModeToggleText.Text = "Exit Kiosk Mode";
                KioskModeToggleIcon.Glyph = "\uE737"; // Leave / Windowed
                BtnExitKioskMode.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 2, 132, 199)); // #0284C7
                
                if (KioskModeControlBadge != null)
                {
                    KioskModeControlBadge.Margin = new Thickness(0, 6, 12, 0);
                }
                if (BtnRestoreKioskBadge != null)
                {
                    BtnRestoreKioskBadge.Margin = new Thickness(0, 6, 12, 0);
                }
            }
            else
            {
                KioskModeToggleText.Text = "Enter Kiosk Mode";
                KioskModeToggleIcon.Glyph = "\uE740"; // FullScreen / Maximize
                BtnExitKioskMode.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 5, 150, 105)); // #059669 Emerald
                
                // In normal mode, system caption buttons take top-right ~188px
                if (KioskModeControlBadge != null)
                {
                    KioskModeControlBadge.Margin = new Thickness(0, 6, 192, 0);
                }
                if (BtnRestoreKioskBadge != null)
                {
                    BtnRestoreKioskBadge.Margin = new Thickness(0, 6, 192, 0);
                }
            }
        }
        catch { }
    }

    private void OnKioskModeToggleClicked(object sender, RoutedEventArgs e)
    {
        ToggleKioskMode();
    }

    private void OnMinimizeKioskBadgeClicked(object sender, RoutedEventArgs e)
    {
        if (KioskModeControlBadge != null) KioskModeControlBadge.Visibility = Visibility.Collapsed;
        if (BtnRestoreKioskBadge != null) BtnRestoreKioskBadge.Visibility = Visibility.Visible;
    }

    private void OnRestoreKioskBadgeClicked(object sender, RoutedEventArgs e)
    {
        if (KioskModeControlBadge != null) KioskModeControlBadge.Visibility = Visibility.Visible;
        if (BtnRestoreKioskBadge != null) BtnRestoreKioskBadge.Visibility = Visibility.Collapsed;
    }

    #endregion
}
