using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Extensions.DependencyInjection;
using AxioVital.App.ViewModels;
using AxioVital.App.Views;

namespace AxioVital.App;

public partial class MainWindow : Window
{
    private IntPtr _hwnd;
    private IntPtr _keyboardHookId = IntPtr.Zero;
    private readonly LowLevelKeyboardProc _hookProc;

    // Windows Hook constants
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int VK_TAB = 0x09;
    private const int VK_SHIFT = 0x10;
    private const int VK_CONTROL = 0x11;
    private const int VK_MENU = 0x12; // Alt
    private const int VK_ESCAPE = 0x1B;
    private const int VK_SPACE = 0x20;
    private const int VK_F = 0x46;
    private const int VK_K = 0x4B;
    private const int VK_M = 0x4D;
    private const int VK_Q = 0x51;
    private const int VK_LWIN = 0x5B;
    private const int VK_RWIN = 0x5C;
    private const int VK_F4 = 0x73;
    private const int VK_F9 = 0x78;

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
        InitializeComponent();

        try
        {
            var iconUri = new Uri("pack://application:,,,/AxioVital;component/Assets/app.ico", UriKind.RelativeOrAbsolute);
            this.Icon = System.Windows.Media.Imaging.BitmapFrame.Create(iconUri);
        }
        catch
        {
            try
            {
                var iconUri = new Uri("pack://application:,,,/Assets/app.ico", UriKind.RelativeOrAbsolute);
                this.Icon = System.Windows.Media.Imaging.BitmapFrame.Create(iconUri);
            }
            catch { }
        }

        _hookProc = HookCallback;

        this.Loaded += (s, e) =>
        {
            var helper = new WindowInteropHelper(this);
            _hwnd = helper.Handle;

            try
            {
                // Install low-level keyboard hook
                using var curProcess = Process.GetCurrentProcess();
                using var curModule = curProcess.MainModule;
                if (curModule != null)
                {
                    _keyboardHookId = SetWindowsHookEx(WH_KEYBOARD_LL, _hookProc, GetModuleHandle(curModule.ModuleName), 0);
                }
            }
            catch { }

            if (App.IsKioskMode)
            {
                EnforceKioskMode(true);
            }

            var authService = App.Services.GetRequiredService<AxioVital.Application.Interfaces.IAuthenticationService>();
            if (authService.IsAuthenticated && authService.CurrentUser != null)
            {
                NavigateToMainShell();
            }
            else
            {
                NavigateToLogin();
            }
        };

        this.Closing += (s, e) =>
        {
            if (_keyboardHookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_keyboardHookId);
                _keyboardHookId = IntPtr.Zero;
            }
        };

        this.Closed += (s, e) =>
        {
            try
            {
                System.Windows.Application.Current?.Shutdown(0);
            }
            catch { }
        };

        // Window-level key event handling (tunneling + bubbling)
        this.PreviewKeyDown += OnWindowKeyDown;
        this.KeyDown += OnWindowKeyDown;
    }

    private void NavigateToWelcome()
    {
        var vm = App.Services.GetRequiredService<WelcomeViewModel>();
        var view = new WelcomeView { DataContext = vm };
        vm.NavigateToLoginAction = NavigateToLogin;
        MainContentHost.Content = view;
    }

    private void NavigateToLogin()
    {
        var vm = App.Services.GetRequiredService<LoginViewModel>();
        var view = new LoginView { DataContext = vm };
        vm.OnLoginSuccess = NavigateToMainShell;
        MainContentHost.Content = view;
    }

    private void NavigateToMainShell()
    {
        var vm = App.Services.GetRequiredService<MainShellViewModel>();
        var view = new MainShellView { DataContext = vm };
        vm.LogoutRequested = NavigateToLogin;
        MainContentHost.Content = view;
    }

    public void FocusGlobalSearch()
    {
        if (MainContentHost.Content is MainShellView shell)
        {
            shell.FocusSearchBox();
        }
    }

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        // Ctrl+Space or Ctrl+F shortcut
        bool isCtrlDown = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
        if (isCtrlDown && (e.Key == Key.Space || e.Key == Key.F))
        {
            FocusGlobalSearch();
            e.Handled = true;
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
        {
            var hookStruct = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            int vkCode = hookStruct.vkCode;

            // Check if application is foreground process
            IntPtr fgWindow = GetForegroundWindow();
            GetWindowThreadProcessId(fgWindow, out uint fgPid);
            bool isAppInForeground = (fgPid == Environment.ProcessId);

            bool ctrlDown = (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0;
            bool shiftDown = (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0;
            bool altDown = (GetAsyncKeyState(VK_MENU) & 0x8000) != 0;

            if (isAppInForeground)
            {
                // Ctrl+Space OR Ctrl+F: Omnibox search
                if (ctrlDown && (vkCode == VK_SPACE || vkCode == VK_F))
                {
                    this.Dispatcher.InvokeAsync(FocusGlobalSearch);
                    return (IntPtr)1;
                }

                // Ctrl+Shift+K: Toggle Kiosk Mode
                if (ctrlDown && shiftDown && vkCode == VK_K)
                {
                    this.Dispatcher.InvokeAsync(ToggleKioskMode);
                    return (IntPtr)1;
                }

                // Ctrl+Shift+M: Open Maintenance Console
                if (ctrlDown && shiftDown && vkCode == VK_M)
                {
                    this.Dispatcher.InvokeAsync(() =>
                    {
                        if (MainContentHost.Content is MainShellView shell)
                        {
                            shell.OpenMaintenanceOverlay();
                        }
                    });
                    return (IntPtr)1;
                }
            }

            // Kiosk lockdown suppression
            if (App.IsKioskMode)
            {
                if (altDown && (vkCode == VK_TAB || vkCode == VK_ESCAPE || vkCode == VK_F4))
                    return (IntPtr)1;

                if (vkCode == VK_LWIN || vkCode == VK_RWIN)
                    return (IntPtr)1;

                if (ctrlDown && vkCode == VK_ESCAPE)
                    return (IntPtr)1;
            }
        }

        return CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
    }

    private void ToggleKioskMode()
    {
        EnforceKioskMode(!App.IsKioskMode);
    }

    private void EnforceKioskMode(bool enable)
    {
        App.IsKioskMode = enable;
        if (enable)
        {
            this.WindowStyle = WindowStyle.None;
            this.WindowState = WindowState.Maximized;
            this.Topmost = true;
            KioskModeBadge.Visibility = Visibility.Visible;
        }
        else
        {
            this.WindowStyle = WindowStyle.SingleBorderWindow;
            this.WindowState = WindowState.Normal;
            this.Topmost = false;
            KioskModeBadge.Visibility = Visibility.Collapsed;
        }
    }

    private void BtnToggleKiosk_Click(object sender, RoutedEventArgs e)
    {
        EnforceKioskMode(false);
    }
}
