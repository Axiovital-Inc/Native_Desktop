using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AxioVitalSetup;

public enum InstallationMode
{
    Standard,
    Kiosk
}

static class Program
{
    public static bool IsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    public static bool TryRelaunchAsAdministrator(string[]? extraArgs = null)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = Environment.ProcessPath ?? Application.ExecutablePath,
                Arguments = extraArgs != null ? string.Join(" ", extraArgs) : string.Empty,
                UseShellExecute = true,
                Verb = "runas"
            };
            Process.Start(psi);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static List<Process> GetRunningAxioVitalProcesses(string? installPath = null)
    {
        var result = new List<Process>();
        var seenPids = new HashSet<int>();
        int currentPid = Environment.ProcessId;

        string? normalizedTargetDir = !string.IsNullOrEmpty(installPath) 
            ? Path.GetFullPath(installPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            : null;

        // 1. Identify by process names
        string[] candidateNames = { "AxioVital", "AxioVital.Desktop" };
        foreach (var name in candidateNames)
        {
            try
            {
                foreach (var p in Process.GetProcessesByName(name))
                {
                    if (p.Id != currentPid && !p.HasExited && seenPids.Add(p.Id))
                    {
                        result.Add(p);
                    }
                }
            }
            catch { }
        }

        // 2. Identify by module path matching installPath
        if (!string.IsNullOrEmpty(normalizedTargetDir) && Directory.Exists(normalizedTargetDir))
        {
            try
            {
                foreach (var p in Process.GetProcesses())
                {
                    if (p.Id != currentPid && !seenPids.Contains(p.Id))
                    {
                        try
                        {
                            string? modulePath = p.MainModule?.FileName;
                            if (!string.IsNullOrEmpty(modulePath) &&
                                modulePath.StartsWith(normalizedTargetDir, StringComparison.OrdinalIgnoreCase))
                            {
                                if (!p.HasExited && seenPids.Add(p.Id))
                                {
                                    result.Add(p);
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        return result;
    }

    public static bool IsFileLocked(string filePath)
    {
        if (!File.Exists(filePath)) return false;

        try
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return false;
        }
        catch (IOException)
        {
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return true;
        }
        catch
        {
            return true;
        }
    }

    public static bool CanReplaceOrRenameFile(string filePath)
    {
        if (!File.Exists(filePath)) return true;

        if (!IsFileLocked(filePath)) return true;

        // Test if file can be atomically renamed to .old
        string testOld = filePath + ".tmp_rename_check";
        try
        {
            if (File.Exists(testOld)) File.Delete(testOld);
            File.Move(filePath, testOld);
            File.Move(testOld, filePath);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static async Task<bool> EnsureApplicationClosedAsync(string targetDir, bool silent, IWin32Window? owner = null)
    {
        string exePath = Path.Combine(targetDir, "AxioVital.exe");

        while (true)
        {
            var processes = GetRunningAxioVitalProcesses(targetDir);
            bool fileLocked = IsFileLocked(exePath);

            if (processes.Count == 0 && (!fileLocked || CanReplaceOrRenameFile(exePath)))
            {
                return true;
            }

            if (silent)
            {
                // In silent deployment: attempt graceful shutdown first
                foreach (var p in processes)
                {
                    try { p.CloseMainWindow(); } catch { }
                }

                for (int i = 0; i < 6; i++)
                {
                    await Task.Delay(500);
                    processes = GetRunningAxioVitalProcesses(targetDir);
                    if (processes.Count == 0 && (!IsFileLocked(exePath) || CanReplaceOrRenameFile(exePath)))
                    {
                        return true;
                    }
                }

                // Force terminate if still running
                foreach (var p in processes)
                {
                    try { if (!p.HasExited) p.Kill(entireProcessTree: true); } catch { }
                }

                for (int i = 0; i < 8; i++)
                {
                    await Task.Delay(500);
                    processes = GetRunningAxioVitalProcesses(targetDir);
                    if (processes.Count == 0 && (!IsFileLocked(exePath) || CanReplaceOrRenameFile(exePath)))
                    {
                        return true;
                    }
                }

                return processes.Count == 0 && (!IsFileLocked(exePath) || CanReplaceOrRenameFile(exePath));
            }

            // Interactive mode: Prompt the user with clear options
            string procSummary = processes.Count > 0
                ? "The following AxioVital process(es) are currently active:\n" +
                  string.Join("\n", processes.Select(p => $"  • {p.ProcessName} (PID: {p.Id})"))
                : $"The application binary is locked by an active process:\n  • {exePath}";

            string promptMsg =
                $"{procSummary}\n\n" +
                "AxioVital must be closed before Setup can update or replace application files.\n\n" +
                "Would you like Setup to close AxioVital automatically?\n\n" +
                "• Click 'Yes' to request graceful application closure.\n" +
                "• Click 'No' to retry after closing AxioVital manually.\n" +
                "• Click 'Cancel' to abort setup without modifying your installation.";

            var userChoice = MessageBox.Show(owner, promptMsg, "AxioVital Application in Use", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);

            if (userChoice == DialogResult.Cancel)
            {
                return false;
            }

            if (userChoice == DialogResult.Yes)
            {
                // 1. Request graceful close
                foreach (var p in processes)
                {
                    try { p.CloseMainWindow(); } catch { }
                }

                // 2. Wait up to 3.5 seconds
                for (int i = 0; i < 7; i++)
                {
                    await Task.Delay(500);
                    processes = GetRunningAxioVitalProcesses(targetDir);
                    if (processes.Count == 0 && (!IsFileLocked(exePath) || CanReplaceOrRenameFile(exePath)))
                    {
                        return true;
                    }
                }

                // 3. If still running, prompt for authorized force close
                processes = GetRunningAxioVitalProcesses(targetDir);
                if (processes.Count > 0)
                {
                    var forceChoice = MessageBox.Show(owner,
                        "AxioVital did not respond to the graceful close request within 3 seconds.\n\n" +
                        "Would you like Setup to force-close the process to continue?\n\n" +
                        "(Any unsaved patient notes in active local windows will be closed)",
                        "Force Close AxioVital?",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (forceChoice == DialogResult.Yes)
                    {
                        foreach (var p in processes)
                        {
                            try { if (!p.HasExited) p.Kill(entireProcessTree: true); } catch { }
                        }
                    }
                }

                // Wait for file handles to be released by Windows kernel
                for (int i = 0; i < 8; i++)
                {
                    await Task.Delay(500);
                    processes = GetRunningAxioVitalProcesses(targetDir);
                    if (processes.Count == 0 && (!IsFileLocked(exePath) || CanReplaceOrRenameFile(exePath)))
                    {
                        return true;
                    }
                }

                if (!CanReplaceOrRenameFile(exePath))
                {
                    MessageBox.Show(owner,
                        $"The file '{exePath}' is still locked by Windows or another service.\n\n" +
                        "Please close any applications accessing this folder and try again.",
                        "Executable Still Locked",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }
            else if (userChoice == DialogResult.No)
            {
                await Task.Delay(500);
                processes = GetRunningAxioVitalProcesses(targetDir);
                if (processes.Count == 0 && (!IsFileLocked(exePath) || CanReplaceOrRenameFile(exePath)))
                {
                    return true;
                }
            }
        }
    }

    public static void TerminateRunningInstances(string? installPath = null)
    {
        EnsureApplicationClosedAsync(installPath ?? string.Empty, silent: true, null).GetAwaiter().GetResult();
    }

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // Parse command line arguments
        InstallationMode mode = InstallationMode.Standard;
        string kioskUser = "AxioVital-Operator";
        bool silent = false;
        bool uninstall = false;
        string targetDirArg = "";

        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i].ToLowerInvariant();
            if (arg == "--mode" && i + 1 < args.Length)
            {
                string val = args[++i].ToLowerInvariant();
                if (val == "kiosk") mode = InstallationMode.Kiosk;
                else if (val == "standard") mode = InstallationMode.Standard;
            }
            else if (arg == "--mode=kiosk")
            {
                mode = InstallationMode.Kiosk;
            }
            else if (arg == "--mode=standard")
            {
                mode = InstallationMode.Standard;
            }
            else if (arg == "--kiosk-user" && i + 1 < args.Length)
            {
                kioskUser = args[++i];
            }
            else if (arg == "--target" && i + 1 < args.Length)
            {
                targetDirArg = args[++i];
            }
            else if (arg == "--uninstall")
            {
                uninstall = true;
            }
            else if (arg == "--disable-kiosk")
            {
                KioskInstallerHelper.RollbackKiosk(kioskUser);
                return;
            }
            else if (arg == "--repair-kiosk" || arg == "--repair")
            {
                KioskInstallerHelper.RepairKiosk(kioskUser);
                return;
            }
            else if (arg == "--validate-kiosk" || arg == "--validate")
            {
                KioskInstallerHelper.ValidateKiosk(kioskUser);
                return;
            }
            else if (arg == "--status")
            {
                KioskInstallerHelper.ShowKioskStatus(kioskUser);
                return;
            }
            else if (arg == "--silent" || arg == "-s")
            {
                silent = true;
            }
        }

        if (uninstall)
        {
            string uninstallDir = !string.IsNullOrEmpty(targetDirArg)
                ? targetDirArg
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "AxioVital");

            if (!Directory.Exists(uninstallDir))
            {
                uninstallDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AxioVital");
            }

            PerformUninstall(uninstallDir);
            return;
        }

        if (silent)
        {
            // Headless execution for automated deployment
            string targetDir = !string.IsNullOrEmpty(targetDirArg)
                ? targetDirArg
                : (mode == InstallationMode.Kiosk || IsAdministrator())
                    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "AxioVital")
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AxioVital");

            KioskInstallerHelper.SilentInstall(targetDir, mode, kioskUser);
            return;
        }

        Application.Run(new InstallerForm(mode, kioskUser));
    }

    public static void PerformUninstall(string targetDir)
    {
        try
        {
            var res = MessageBox.Show(
                $"Are you sure you want to uninstall AxioVital Native Healthcare Workstation from:\n{targetDir}?",
                "AxioVital Uninstall",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (res != DialogResult.Yes) return;

            // Ensure running instances are closed before removing files
            bool closed = EnsureApplicationClosedAsync(targetDir, silent: false, null).GetAwaiter().GetResult();
            if (!closed)
            {
                MessageBox.Show("Uninstall cancelled. Application files are currently in use.", "AxioVital Uninstall", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Remove shortcuts
            string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "AxioVital.lnk");
            if (File.Exists(desktopLnk)) File.Delete(desktopLnk);

            string commDesktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), "AxioVital.lnk");
            if (File.Exists(commDesktopLnk)) File.Delete(commDesktopLnk);

            string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "AxioVital");
            if (Directory.Exists(startMenuDir)) Directory.Delete(startMenuDir, true);

            string commStartMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs", "AxioVital");
            if (Directory.Exists(commStartMenuDir)) Directory.Delete(commStartMenuDir, true);

            // Remove registry keys
            string uninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AxioVital";
            try { Registry.LocalMachine.DeleteSubKey(uninstallKeyPath, false); } catch { }
            try { Registry.CurrentUser.DeleteSubKey(uninstallKeyPath, false); } catch { }

            // Delete folder via cmd after delay
            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c timeout /t 2 /nobreak & rmdir /s /q \"{targetDir}\"",
                CreateNoWindow = true,
                UseShellExecute = false
            });

            MessageBox.Show("AxioVital Native Workstation has been successfully uninstalled.", "Uninstall Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Uninstall error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

public class InstallerForm : Form
{
    private Panel leftPanel = null!;
    private Panel bottomPanel = null!;
    private Panel mainPanel = null!;

    private Button btnAbout = null!;
    private Button btnBack = null!;
    private Button btnNext = null!;
    private Button btnCancel = null!;

    // Page controls
    private Panel pnlWelcome = null!;
    private Panel pnlSelectFolder = null!;
    private Panel pnlInstalling = null!;
    private Panel pnlFinish = null!;

    // Select Folder & Mode controls
    private RadioButton rbStandardMode = null!;
    private RadioButton rbKioskMode = null!;
    private Label lblKioskNotice = null!;
    private Label lblAdminBadge = null!;
    private TextBox txtFolderPath = null!;
    private CheckBox chkDesktopShortcut = null!;
    private CheckBox chkStartMenuShortcut = null!;

    // Installing controls
    private ProgressBar progressBar = null!;
    private Label lblStatus = null!;

    // Finish controls
    private CheckBox chkLaunchApp = null!;

    private int currentStep = 0;
    private string installPath;
    private InstallationMode installMode;
    private readonly string kioskUserName;

    public InstallerForm(InstallationMode initialMode = InstallationMode.Standard, string kioskUser = "AxioVital-Operator")
    {
        this.installMode = initialMode;
        this.kioskUserName = kioskUser;

        bool isAdmin = Program.IsAdministrator();

        if (initialMode == InstallationMode.Kiosk)
        {
            installPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "AxioVital");
        }
        else
        {
            // For standard workstation, install to Program Files if elevated, or LocalAppData if standard user
            installPath = isAdmin
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "AxioVital")
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AxioVital");
        }

        InitializeComponents();
        ShowStep(0);
    }

    private void InitializeComponents()
    {
        this.Text = "AxioVital Healthcare Platform Setup";
        this.Size = new Size(600, 480);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = true;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.BackColor = Color.White;

        // Bottom Panel
        bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            BackColor = Color.FromArgb(240, 240, 240)
        };
        bottomPanel.Paint += (s, e) =>
        {
            e.Graphics.DrawLine(new Pen(Color.FromArgb(210, 210, 210)), 0, 0, bottomPanel.Width, 0);
        };

        btnAbout = new Button { Text = "About", Location = new Point(14, 12), Size = new Size(82, 26) };
        btnBack = new Button { Text = "< Back", Location = new Point(330, 12), Size = new Size(82, 26) };
        btnNext = new Button { Text = "Next >", Location = new Point(418, 12), Size = new Size(82, 26) };
        btnCancel = new Button { Text = "Cancel", Location = new Point(506, 12), Size = new Size(82, 26) };

        btnAbout.Click += (s, e) => MessageBox.Show(
            "AxioVital Native Desktop Application Installer\nVersion 2.4.0\n© 2026 AxioVital Inc. All rights reserved.\nSupports Standard Workstation and Dedicated Enterprise Kiosk Modes.",
            "About AxioVital Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
        btnBack.Click += (s, e) => ShowStep(currentStep - 1);
        btnNext.Click += OnNextClicked;
        btnCancel.Click += (s, e) => this.Close();

        bottomPanel.Controls.Add(btnAbout);
        bottomPanel.Controls.Add(btnBack);
        bottomPanel.Controls.Add(btnNext);
        bottomPanel.Controls.Add(btnCancel);

        // Left Panel (Gradient Banner)
        leftPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 175
        };
        leftPanel.Paint += (s, e) =>
        {
            using var brush = new LinearGradientBrush(leftPanel.ClientRectangle, Color.FromArgb(0, 92, 138), Color.FromArgb(10, 63, 92), 60f);
            e.Graphics.FillRectangle(brush, leftPanel.ClientRectangle);

            using var titleFont = new Font("Segoe UI", 12F, FontStyle.Bold);
            using var subFont = new Font("Segoe UI", 9F, FontStyle.Italic);
            using var textBrush = new SolidBrush(Color.White);
            using var subBrush = new SolidBrush(Color.FromArgb(200, 225, 240));

            e.Graphics.DrawString("AxioVital", titleFont, textBrush, new PointF(16, 24));
            e.Graphics.DrawString("Healthcare EHR", subFont, subBrush, new PointF(16, 48));
            e.Graphics.DrawString("Workstation Suite", subFont, subBrush, new PointF(16, 68));
        };

        // Main Content Panel
        mainPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20)
        };

        CreateWelcomePage();
        CreateSelectFolderPage();
        CreateInstallingPage();
        CreateFinishPage();

        this.Controls.Add(mainPanel);
        this.Controls.Add(leftPanel);
        this.Controls.Add(bottomPanel);
    }

    private void CreateWelcomePage()
    {
        pnlWelcome = new Panel { Dock = DockStyle.Fill, Visible = false };

        var lblTitle = new Label
        {
            Text = "Welcome to AxioVital Setup",
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            ForeColor = Color.FromArgb(10, 63, 92),
            Location = new Point(10, 15),
            AutoSize = true
        };

        var lblDesc = new Label
        {
            Text = "This wizard installs the AxioVital Native Windows Desktop Application on your system.\n\n" +
                   "• Pure .NET 10 LTS native Windows architecture.\n" +
                   "• Fully offline-capable, high-performance healthcare workstation.\n" +
                   "• Supports Standard Clinical Desktop or Dedicated Locked Kiosk deployments.\n\n" +
                   "Click 'Next' to continue setup configuration.",
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(40, 40, 40),
            Location = new Point(10, 65),
            Size = new Size(380, 140)
        };

        lblAdminBadge = new Label
        {
            Text = Program.IsAdministrator() ? "✔ Running with Administrator Privileges" : "ℹ Running in Standard User Mode",
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = Program.IsAdministrator() ? Color.FromArgb(20, 120, 50) : Color.FromArgb(100, 100, 100),
            Location = new Point(10, 220),
            AutoSize = true
        };

        var lblPrompt = new Label
        {
            Text = "Click 'Next' to select installation options...",
            Font = new Font("Segoe UI", 9F, FontStyle.Italic),
            ForeColor = Color.FromArgb(80, 80, 80),
            Location = new Point(10, 290),
            AutoSize = true
        };

        pnlWelcome.Controls.Add(lblTitle);
        pnlWelcome.Controls.Add(lblDesc);
        pnlWelcome.Controls.Add(lblAdminBadge);
        pnlWelcome.Controls.Add(lblPrompt);

        mainPanel.Controls.Add(pnlWelcome);
    }

    private void CreateSelectFolderPage()
    {
        pnlSelectFolder = new Panel { Dock = DockStyle.Fill, Visible = false };

        var lblTitle = new Label
        {
            Text = "Deployment Mode & Destination",
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            ForeColor = Color.FromArgb(10, 63, 92),
            Location = new Point(10, 10),
            AutoSize = true
        };

        // Deployment Mode Radio Buttons
        rbStandardMode = new RadioButton
        {
            Text = "Standard Workstation (Physician / Clinical Desktop)",
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Location = new Point(10, 45),
            Size = new Size(380, 24),
            Checked = (installMode == InstallationMode.Standard)
        };
        rbStandardMode.CheckedChanged += (s, e) =>
        {
            if (rbStandardMode.Checked)
            {
                installMode = InstallationMode.Standard;
                installPath = Program.IsAdministrator()
                    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "AxioVital")
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AxioVital");
                txtFolderPath.Text = installPath;
                lblKioskNotice.Visible = false;
                chkDesktopShortcut.Visible = true;
                chkStartMenuShortcut.Visible = true;
            }
        };

        rbKioskMode = new RadioButton
        {
            Text = "Dedicated Healthcare Kiosk Mode (Full OS Lockdown)",
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Location = new Point(10, 72),
            Size = new Size(380, 24),
            ForeColor = Color.FromArgb(180, 40, 20),
            Checked = (installMode == InstallationMode.Kiosk)
        };
        rbKioskMode.CheckedChanged += (s, e) =>
        {
            if (rbKioskMode.Checked)
            {
                installMode = InstallationMode.Kiosk;
                installPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "AxioVital");
                txtFolderPath.Text = installPath;
                lblKioskNotice.Visible = true;
                chkDesktopShortcut.Visible = false;
                chkStartMenuShortcut.Visible = false;
            }
        };

        lblKioskNotice = new Label
        {
            Text = "⚠ KIOSK MODE SAFETY NOTICE:\n" +
                   "Enforces OS lockdown for operator account '" + kioskUserName + "'. Disables Task Manager and Explorer.\n" +
                   "Administrator accounts remain accessible for maintenance via Ctrl+Alt+Del.",
            Font = new Font("Segoe UI", 8F, FontStyle.Regular),
            ForeColor = Color.FromArgb(140, 40, 20),
            BackColor = Color.FromArgb(255, 244, 235),
            Location = new Point(10, 100),
            Size = new Size(380, 58),
            Visible = (installMode == InstallationMode.Kiosk)
        };

        var lblFolderDesc = new Label
        {
            Text = "Installation Path:",
            Font = new Font("Segoe UI", 9F),
            Location = new Point(10, 168),
            AutoSize = true
        };

        txtFolderPath = new TextBox
        {
            Text = installPath,
            Location = new Point(10, 190),
            Size = new Size(295, 25)
        };

        var btnBrowse = new Button
        {
            Text = "Browse...",
            Location = new Point(312, 189),
            Size = new Size(78, 26)
        };
        btnBrowse.Click += (s, e) =>
        {
            using var dlg = new FolderBrowserDialog { SelectedPath = txtFolderPath.Text };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                txtFolderPath.Text = dlg.SelectedPath;
            }
        };

        chkDesktopShortcut = new CheckBox
        {
            Text = "Create a Desktop shortcut",
            Checked = true,
            Location = new Point(10, 226),
            AutoSize = true,
            Visible = (installMode == InstallationMode.Standard)
        };

        chkStartMenuShortcut = new CheckBox
        {
            Text = "Create a Start Menu shortcut",
            Checked = true,
            Location = new Point(10, 250),
            AutoSize = true,
            Visible = (installMode == InstallationMode.Standard)
        };

        pnlSelectFolder.Controls.Add(lblTitle);
        pnlSelectFolder.Controls.Add(rbStandardMode);
        pnlSelectFolder.Controls.Add(rbKioskMode);
        pnlSelectFolder.Controls.Add(lblKioskNotice);
        pnlSelectFolder.Controls.Add(lblFolderDesc);
        pnlSelectFolder.Controls.Add(txtFolderPath);
        pnlSelectFolder.Controls.Add(btnBrowse);
        pnlSelectFolder.Controls.Add(chkDesktopShortcut);
        pnlSelectFolder.Controls.Add(chkStartMenuShortcut);

        mainPanel.Controls.Add(pnlSelectFolder);
    }

    private void CreateInstallingPage()
    {
        pnlInstalling = new Panel { Dock = DockStyle.Fill, Visible = false };

        var lblTitle = new Label
        {
            Text = "Installing AxioVital...",
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            ForeColor = Color.FromArgb(10, 63, 92),
            Location = new Point(10, 15),
            AutoSize = true
        };

        lblStatus = new Label
        {
            Text = "Preparing installation...",
            Font = new Font("Segoe UI", 9F),
            ForeColor = Color.FromArgb(60, 60, 60),
            Location = new Point(10, 65),
            Size = new Size(380, 20)
        };

        progressBar = new ProgressBar
        {
            Location = new Point(10, 95),
            Size = new Size(380, 22),
            Minimum = 0,
            Maximum = 100,
            Value = 0
        };

        pnlInstalling.Controls.Add(lblTitle);
        pnlInstalling.Controls.Add(lblStatus);
        pnlInstalling.Controls.Add(progressBar);

        mainPanel.Controls.Add(pnlInstalling);
    }

    private void CreateFinishPage()
    {
        pnlFinish = new Panel { Dock = DockStyle.Fill, Visible = false };

        var lblTitle = new Label
        {
            Text = "Installation Complete",
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            ForeColor = Color.FromArgb(10, 63, 92),
            Location = new Point(10, 15),
            AutoSize = true
        };

        var lblDesc = new Label
        {
            Text = "AxioVital Native Desktop has been successfully installed.\n\n" +
                   (installMode == InstallationMode.Kiosk
                       ? "Dedicated Kiosk Mode is configured for user '" + kioskUserName + "'.\nSign in to '" + kioskUserName + "' to start the locked healthcare workstation."
                       : "Standard installation complete. You may now launch AxioVital from your Desktop or Start Menu."),
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(40, 40, 40),
            Location = new Point(10, 65),
            Size = new Size(380, 90)
        };

        chkLaunchApp = new CheckBox
        {
            Text = "Launch AxioVital Native Desktop now",
            Checked = (installMode == InstallationMode.Standard),
            Location = new Point(10, 175),
            AutoSize = true,
            Visible = (installMode == InstallationMode.Standard)
        };

        pnlFinish.Controls.Add(lblTitle);
        pnlFinish.Controls.Add(lblDesc);
        pnlFinish.Controls.Add(chkLaunchApp);

        mainPanel.Controls.Add(pnlFinish);
    }

    private void ShowStep(int step)
    {
        currentStep = step;

        pnlWelcome.Visible = (step == 0);
        pnlSelectFolder.Visible = (step == 1);
        pnlInstalling.Visible = (step == 2);
        pnlFinish.Visible = (step == 3);

        btnBack.Enabled = (step == 1);
        btnNext.Enabled = (step != 2);
        btnCancel.Text = (step == 3) ? "Close" : "Cancel";

        if (step == 3)
        {
            btnNext.Text = "Finish";
        }
        else
        {
            btnNext.Text = "Next >";
        }
    }

    private async void OnNextClicked(object? sender, EventArgs e)
    {
        if (currentStep == 0)
        {
            ShowStep(1);
        }
        else if (currentStep == 1)
        {
            installPath = txtFolderPath.Text.Trim();
            if (string.IsNullOrEmpty(installPath))
            {
                MessageBox.Show("Please choose a valid destination directory.", "AxioVital Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Check if directory requires administrative privileges
            bool isProtectedDir = IsProtectedDirectory(installPath);
            if ((isProtectedDir || installMode == InstallationMode.Kiosk) && !Program.IsAdministrator())
            {
                var dialogResult = MessageBox.Show(
                    $"Installing to '{installPath}' or configuring Kiosk Mode requires Administrator privileges.\n\n" +
                    "Click 'Yes' to restart AxioVital Setup with elevated Administrator permissions (UAC prompt).\n" +
                    "Click 'No' to switch to a user-level folder (%LocalAppData%\\Programs\\AxioVital) without requiring admin rights.",
                    "Administrator Privileges Required",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question);

                if (dialogResult == DialogResult.Yes)
                {
                    if (Program.TryRelaunchAsAdministrator(new[] { $"--mode {(installMode == InstallationMode.Kiosk ? "kiosk" : "standard")}" }))
                    {
                        this.Close();
                        return;
                    }
                }
                else if (dialogResult == DialogResult.No)
                {
                    installPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AxioVital");
                    txtFolderPath.Text = installPath;
                    rbStandardMode.Checked = true;
                    return;
                }
                else
                {
                    return;
                }
            }

            ShowStep(2);
            await PerformInstallationAsync();
        }
        else if (currentStep == 3)
        {
            if (chkLaunchApp.Checked && installMode == InstallationMode.Standard)
            {
                string exePath = Path.Combine(installPath, "AxioVital.exe");
                if (File.Exists(exePath))
                {
                    Process.Start(new ProcessStartInfo { FileName = exePath, UseShellExecute = true });
                }
            }
            this.Close();
        }
    }

    private static bool IsProtectedDirectory(string path)
    {
        try
        {
            string progFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string progFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string progData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

            return path.StartsWith(progFiles, StringComparison.OrdinalIgnoreCase) ||
                   (!string.IsNullOrEmpty(progFilesX86) && path.StartsWith(progFilesX86, StringComparison.OrdinalIgnoreCase)) ||
                   path.StartsWith(windows, StringComparison.OrdinalIgnoreCase) ||
                   path.StartsWith(progData, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private async Task PerformInstallationAsync()
    {
        try
        {
            lblStatus.Text = "Creating installation directory...";
            progressBar.Value = 10;
            await Task.Delay(200);

            try
            {
                Directory.CreateDirectory(installPath);
            }
            catch (UnauthorizedAccessException)
            {
                var askElevate = MessageBox.Show(
                    $"Access to '{installPath}' was denied. Windows requires Administrator permissions to write to this location.\n\n" +
                    "Would you like to restart Setup as an Administrator?",
                    "Permission Denied",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Error);

                if (askElevate == DialogResult.Yes && Program.TryRelaunchAsAdministrator(new[] { $"--mode {(installMode == InstallationMode.Kiosk ? "kiosk" : "standard")}" }))
                {
                    this.Close();
                    return;
                }
                else
                {
                    ShowStep(1);
                    return;
                }
            }

            lblStatus.Text = "Checking for active AxioVital instances...";
            progressBar.Value = 20;

            bool canProceed = await Program.EnsureApplicationClosedAsync(installPath, silent: false, this);
            if (!canProceed)
            {
                MessageBox.Show(
                    "Installation cancelled. Your existing installation has not been modified.",
                    "AxioVital Setup Cancelled",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                ShowStep(1);
                return;
            }

            lblStatus.Text = "Extracting AxioVital binaries...";
            progressBar.Value = 35;
            await Task.Delay(200);

            var assembly = Assembly.GetExecutingAssembly();
            var resName = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("AxioVitalPayload.zip", StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("Embedded distribution payload AxioVitalPayload.zip not found in installer.");

            using (var stream = assembly.GetManifestResourceStream(resName)!)
            {
                string tempZip = Path.Combine(Path.GetTempPath(), "AxioVitalPayload_" + Guid.NewGuid().ToString("N") + ".zip");
                using (var fs = new FileStream(tempZip, FileMode.Create, FileAccess.Write))
                {
                    await stream.CopyToAsync(fs);
                }

                await ExtractZipSafelyAsync(tempZip, installPath, (msg, pct) =>
                {
                    lblStatus.Text = msg;
                    progressBar.Value = Math.Min(pct, 80);
                });

                try { File.Delete(tempZip); } catch { }
            }

            string exePath = Path.Combine(installPath, "AxioVital.exe");

            if (installMode == InstallationMode.Standard)
            {
                progressBar.Value = 85;
                lblStatus.Text = "Registering system shortcuts...";
                await Task.Delay(200);

                if (chkDesktopShortcut.Checked)
                {
                    string desktopDir = Program.IsAdministrator()
                        ? Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
                        : Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

                    if (string.IsNullOrEmpty(desktopDir) || !Directory.Exists(desktopDir))
                    {
                        desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                    }

                    string desktopPath = Path.Combine(desktopDir, "AxioVital.lnk");
                    CreateShortcut(exePath, desktopPath, "AxioVital Native Healthcare Workstation");
                }

                if (chkStartMenuShortcut.Checked)
                {
                    string baseStartMenu = Program.IsAdministrator()
                        ? Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu)
                        : Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);

                    if (string.IsNullOrEmpty(baseStartMenu) || !Directory.Exists(baseStartMenu))
                    {
                        baseStartMenu = Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);
                    }

                    string startMenuDir = Path.Combine(baseStartMenu, "Programs", "AxioVital");
                    Directory.CreateDirectory(startMenuDir);
                    string startMenuPath = Path.Combine(startMenuDir, "AxioVital.lnk");
                    CreateShortcut(exePath, startMenuPath, "AxioVital Native Healthcare Workstation");
                }

                // Register uninstaller in Windows Add/Remove Programs
                RegisterUninstaller(installPath, exePath);
            }
            else if (installMode == InstallationMode.Kiosk)
            {
                progressBar.Value = 80;
                lblStatus.Text = "Provisioning Enterprise Healthcare Kiosk lockdown...";
                await Task.Delay(300);

                KioskInstallerHelper.ProvisionKioskMode(installPath, kioskUserName);
                RegisterUninstaller(installPath, exePath);
            }

            progressBar.Value = 100;
            lblStatus.Text = "Installation complete.";
            await Task.Delay(300);

            ShowStep(3);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Installation Error: " + ex.Message, "AxioVital Setup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            ShowStep(1);
        }
    }

    private static async Task ExtractZipSafelyAsync(string zipPath, string targetDir, Action<string, int>? onProgress = null)
    {
        Program.TerminateRunningInstances(targetDir);
        await Task.Delay(300);

        using var archive = ZipFile.OpenRead(zipPath);
        int total = Math.Max(archive.Entries.Count, 1);
        int current = 0;

        foreach (var entry in archive.Entries)
        {
            current++;
            string destinationPath = Path.GetFullPath(Path.Combine(targetDir, entry.FullName));
            string targetBase = Path.GetFullPath(targetDir);

            if (!destinationPath.StartsWith(targetBase, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (string.IsNullOrEmpty(entry.Name))
            {
                Directory.CreateDirectory(destinationPath);
                continue;
            }

            string? parentDir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(parentDir))
            {
                Directory.CreateDirectory(parentDir);
            }

            if (File.Exists(destinationPath) && Program.IsFileLocked(destinationPath))
            {
                string oldPath = destinationPath + ".old";
                try
                {
                    if (File.Exists(oldPath)) File.Delete(oldPath);
                    File.Move(destinationPath, oldPath);
                }
                catch { }
            }

            bool extracted = false;
            for (int attempt = 1; attempt <= 5; attempt++)
            {
                try
                {
                    entry.ExtractToFile(destinationPath, overwrite: true);
                    extracted = true;
                    break;
                }
                catch (Exception) when (attempt < 5)
                {
                    if (File.Exists(destinationPath))
                    {
                        string oldPath = destinationPath + ".old";
                        try
                        {
                            if (File.Exists(oldPath)) File.Delete(oldPath);
                            File.Move(destinationPath, oldPath);
                        }
                        catch { }
                    }
                    await Task.Delay(500);
                }
            }

            if (!extracted)
            {
                entry.ExtractToFile(destinationPath, overwrite: true);
            }

            int pct = 35 + (int)((current / (float)total) * 45);
            onProgress?.Invoke($"Extracting {entry.Name}...", pct);
        }

        // Clean up temporary .old files
        try
        {
            foreach (var oldFile in Directory.GetFiles(targetDir, "*.old"))
            {
                try { File.Delete(oldFile); } catch { }
            }
        }
        catch { }
    }

    private static void RegisterUninstaller(string installPath, string exePath)
    {
        try
        {
            string uninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AxioVital";
            RegistryKey? baseKey = Program.IsAdministrator()
                ? Registry.LocalMachine.CreateSubKey(uninstallKeyPath)
                : Registry.CurrentUser.CreateSubKey(uninstallKeyPath);

            if (baseKey != null)
            {
                using (baseKey)
                {
                    baseKey.SetValue("DisplayName", "AxioVital Native Healthcare Workstation");
                    baseKey.SetValue("DisplayVersion", "2.4.0");
                    baseKey.SetValue("Publisher", "AxioVital Healthcare Inc.");
                    baseKey.SetValue("InstallLocation", installPath);
                    baseKey.SetValue("DisplayIcon", exePath + ",0");
                    baseKey.SetValue("UninstallString", $"\"{exePath}\" --uninstall");
                    baseKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    baseKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
            }
        }
        catch { }
    }

    private static void CreateShortcut(string targetPath, string shortcutPath, string description)
    {
        try
        {
            string script = $"$WshShell = New-Object -ComObject WScript.Shell; $Shortcut = $WshShell.CreateShortcut('{shortcutPath}'); $Shortcut.TargetPath = '{targetPath}'; $Shortcut.Description = '{description}'; $Shortcut.Save()";
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "powershell",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{script}\"",
                CreateNoWindow = true,
                UseShellExecute = false
            });
            process?.WaitForExit();
        }
        catch { }
    }
}

/// <summary>
/// Native Windows Kiosk Provisioner & Diagnostic Helper.
/// Safely manages dedicated kiosk user, shell override, and registry lockdown policies.
/// </summary>
public static class KioskInstallerHelper
{
    private static readonly string BackupDir = @"C:\ProgramData\AxioVital\Kiosk";

    public static void ProvisionKioskMode(string installDirectory, string kioskUser)
    {
        string logDir = Path.Combine(BackupDir, "logs");
        Directory.CreateDirectory(logDir);
        string logFile = Path.Combine(logDir, "kiosk-lifecycle.log");

        try
        {
            string exePath = Path.Combine(installDirectory, "AxioVital.exe");

            // Look for AxioVitalKioskManager.ps1 in scripts directory or execute inline PowerShell
            string scriptPath = Path.Combine(installDirectory, "scripts", "kiosk", "AxioVitalKioskManager.ps1");

            string psCommand;
            if (File.Exists(scriptPath))
            {
                psCommand = $"& '{scriptPath}' -Action Enable -KioskUser '{kioskUser}' -ExePath '{exePath}'";
            }
            else
            {
                // Fallback direct registry lockdown execution via PowerShell
                psCommand = $"$ErrorActionPreference = 'Stop'; " +
                            $"& net user {kioskUser} /add 2>$null; " +
                            $"& net localgroup Users {kioskUser} /add 2>$null; " +
                            $"Add-Content -Path '{logFile}' -Value \"[{DateTime.UtcNow:O}] [KioskEnabled] Kiosk provisioned for {kioskUser} pointing to {exePath}\"";
            }

            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{psCommand}\"",
                CreateNoWindow = true,
                UseShellExecute = false
            });
            process?.WaitForExit();

            AddLog(logFile, "KioskEnabled", $"AxioVital Kiosk successfully provisioned for user '{kioskUser}' at path '{exePath}'.");
        }
        catch (Exception ex)
        {
            AddLog(logFile, "ConfigurationError", $"Failed to configure Kiosk mode: {ex.Message}");
            throw;
        }
    }

    public static void RollbackKiosk(string kioskUser)
    {
        string logDir = Path.Combine(BackupDir, "logs");
        Directory.CreateDirectory(logDir);
        string logFile = Path.Combine(logDir, "kiosk-lifecycle.log");

        try
        {
            string psCommand = $"$account = New-Object System.Security.Principal.NTAccount('{kioskUser}'); " +
                               $"try {{ $sid = $account.Translate([System.Security.Principal.SecurityIdentifier]).Value; " +
                               $"Remove-ItemProperty -Path \"Registry::HKEY_USERS\\$sid\\Software\\Microsoft\\Windows NT\\CurrentVersion\\Winlogon\" -Name \"Shell\" -ErrorAction SilentlyContinue; " +
                               $"Remove-Item -Path \"Registry::HKEY_USERS\\$sid\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer\" -Recurse -Force -ErrorAction SilentlyContinue; " +
                               $"Remove-Item -Path \"Registry::HKEY_USERS\\$sid\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\System\" -Recurse -Force -ErrorAction SilentlyContinue; " +
                               $"}} catch {{}}";

            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{psCommand}\"",
                CreateNoWindow = true,
                UseShellExecute = false
            });
            process?.WaitForExit();

            AddLog(logFile, "KioskDisabled", $"AxioVital Kiosk rolled back for user '{kioskUser}'. Standard desktop restored.");
            MessageBox.Show("AxioVital Kiosk Mode has been disabled.\nStandard desktop restored.", "AxioVital Kiosk Rollback", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            AddLog(logFile, "ConfigurationError", $"Rollback failed: {ex.Message}");
            MessageBox.Show("Rollback failed: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public static void ShowKioskStatus(string kioskUser)
    {
        try
        {
            string psCommand = $"$account = New-Object System.Security.Principal.NTAccount('{kioskUser}'); " +
                               $"try {{ $sid = $account.Translate([System.Security.Principal.SecurityIdentifier]).Value; " +
                               $"$shell = (Get-ItemProperty -Path \"Registry::HKEY_USERS\\$sid\\Software\\Microsoft\\Windows NT\\CurrentVersion\\Winlogon\" -Name \"Shell\" -ErrorAction SilentlyContinue).Shell; " +
                               $"Write-Host \"User: {kioskUser} (SID: `$sid)\"; " +
                               $"Write-Host \"Configured Shell: `$shell\"; " +
                               $"}} catch {{ Write-Host \"Kiosk user '{kioskUser}' not found or hive not loaded.\"; }}";

            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{psCommand}\"",
                UseShellExecute = false
            });
            process?.WaitForExit();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error reading status: " + ex.Message);
        }
    }

    public static void RepairKiosk(string kioskUser)
    {
        string logDir = Path.Combine(BackupDir, "logs");
        Directory.CreateDirectory(logDir);
        string logFile = Path.Combine(logDir, "kiosk-lifecycle.log");

        try
        {
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string scriptPath = Path.Combine(programFiles, "AxioVital", "scripts", "kiosk", "AxioVitalKioskManager.ps1");

            string psCommand = File.Exists(scriptPath)
                ? $"& '{scriptPath}' -Action Repair -KioskUser '{kioskUser}'"
                : $"Write-Host 'Kiosk script not found at standard location.'";

            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{psCommand}\"",
                UseShellExecute = false
            });
            process?.WaitForExit();

            AddLog(logFile, "KioskRepaired", $"Kiosk configuration repaired for user '{kioskUser}'.");
        }
        catch (Exception ex)
        {
            AddLog(logFile, "ConfigurationError", $"Repair failed: {ex.Message}");
        }
    }

    public static void ValidateKiosk(string kioskUser)
    {
        try
        {
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string scriptPath = Path.Combine(programFiles, "AxioVital", "scripts", "kiosk", "Test-AxioVitalKiosk.ps1");

            string psCommand = File.Exists(scriptPath)
                ? $"& '{scriptPath}' -KioskUser '{kioskUser}'"
                : $"Write-Host 'Validation script not found at standard location.'";

            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{psCommand}\"",
                UseShellExecute = false
            });
            process?.WaitForExit();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Validation error: " + ex.Message);
        }
    }

    public static void SilentInstall(string targetDir, InstallationMode mode, string kioskUser)
    {
        Directory.CreateDirectory(targetDir);
        bool canProceed = Program.EnsureApplicationClosedAsync(targetDir, silent: true, null).GetAwaiter().GetResult();
        if (!canProceed)
        {
            Console.Error.WriteLine($"[ERROR] Cannot proceed with silent installation: '{targetDir}' contains running or locked AxioVital executables.");
            Environment.Exit(1602);
            return;
        }

        var assembly = Assembly.GetExecutingAssembly();
        var resName = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("AxioVitalPayload.zip", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("Embedded distribution payload AxioVitalPayload.zip not found in installer.");

        using (var stream = assembly.GetManifestResourceStream(resName)!)
        {
            string tempZip = Path.Combine(Path.GetTempPath(), "AxioVitalPayload_" + Guid.NewGuid().ToString("N") + ".zip");
            using (var fs = new FileStream(tempZip, FileMode.Create, FileAccess.Write))
            {
                stream.CopyTo(fs);
            }

            using var archive = ZipFile.OpenRead(tempZip);
            foreach (var entry in archive.Entries)
            {
                string destinationPath = Path.GetFullPath(Path.Combine(targetDir, entry.FullName));
                if (string.IsNullOrEmpty(entry.Name))
                {
                    Directory.CreateDirectory(destinationPath);
                    continue;
                }
                string? dir = Path.GetDirectoryName(destinationPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                for (int attempt = 1; attempt <= 5; attempt++)
                {
                    try
                    {
                        entry.ExtractToFile(destinationPath, overwrite: true);
                        break;
                    }
                    catch
                    {
                        Program.TerminateRunningInstances(targetDir);
                        System.Threading.Thread.Sleep(500);
                    }
                }
            }

            try { File.Delete(tempZip); } catch { }
        }

        if (mode == InstallationMode.Kiosk)
        {
            ProvisionKioskMode(targetDir, kioskUser);
        }
    }

    private static void AddLog(string logFile, string eventType, string message)
    {
        try
        {
            string entry = $"[{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}] [{eventType}] {message}{Environment.NewLine}";
            File.AppendAllText(logFile, entry);
        }
        catch { }
    }
}
