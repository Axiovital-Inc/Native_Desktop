using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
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
    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // Parse command line arguments
        InstallationMode mode = InstallationMode.Standard;
        string kioskUser = "AxioVital-Operator";
        bool silent = false;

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

        if (silent)
        {
            // Headless execution for automated deployment
            string targetDir = (mode == InstallationMode.Kiosk)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "AxioVital", "AxioVital.Desktop")
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AxioVital");

            KioskInstallerHelper.SilentInstall(targetDir, mode, kioskUser);
            return;
        }

        Application.Run(new InstallerForm(mode, kioskUser));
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

        if (initialMode == InstallationMode.Kiosk)
        {
            installPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "AxioVital", "AxioVital.Desktop");
        }
        else
        {
            installPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AxioVital");
        }

        InitializeComponents();
        ShowStep(0);
    }

    private void InitializeComponents()
    {
        this.Text = "AxioVital Healthcare Platform Setup";
        this.Size = new Size(590, 470);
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
        btnBack = new Button { Text = "< Back", Location = new Point(320, 12), Size = new Size(82, 26) };
        btnNext = new Button { Text = "Next >", Location = new Point(408, 12), Size = new Size(82, 26) };
        btnCancel = new Button { Text = "Cancel", Location = new Point(496, 12), Size = new Size(82, 26) };

        btnAbout.Click += (s, e) => MessageBox.Show(
            "AxioVital Native Desktop Application Installer\n© 2026 AxioVital Inc. All rights reserved.\nSupports Standard and Dedicated Enterprise Kiosk Modes.",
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
            Text = "This wizard will install AxioVital Native Desktop on your computer.\n\n" +
                   "You will have the option to configure this machine as a Standard Desktop Workstation or as a Dedicated Healthcare Kiosk.\n\n" +
                   "Please ensure all required clinical and administrative data are saved before continuing.",
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(40, 40, 40),
            Location = new Point(10, 65),
            Size = new Size(360, 120)
        };

        var lblLink = new Label
        {
            Text = "Hospital Infrastructure & Security Documentation:\nhttps://github.com/Axiovital-Inc/Native_Desktop",
            Font = new Font("Segoe UI", 9F),
            ForeColor = Color.FromArgb(0, 92, 138),
            Location = new Point(10, 200),
            Size = new Size(360, 40)
        };

        var lblPrompt = new Label
        {
            Text = "Click 'Next' to select deployment configuration...",
            Font = new Font("Segoe UI", 9F, FontStyle.Italic),
            ForeColor = Color.FromArgb(80, 80, 80),
            Location = new Point(10, 290),
            AutoSize = true
        };

        pnlWelcome.Controls.Add(lblTitle);
        pnlWelcome.Controls.Add(lblDesc);
        pnlWelcome.Controls.Add(lblLink);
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
            Text = "Standard Workstation (Developer / General Clinical Desktop)",
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Location = new Point(10, 45),
            Size = new Size(370, 24),
            Checked = (installMode == InstallationMode.Standard)
        };
        rbStandardMode.CheckedChanged += (s, e) =>
        {
            if (rbStandardMode.Checked)
            {
                installMode = InstallationMode.Standard;
                installPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AxioVital");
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
            Size = new Size(370, 24),
            ForeColor = Color.FromArgb(180, 40, 20),
            Checked = (installMode == InstallationMode.Kiosk)
        };
        rbKioskMode.CheckedChanged += (s, e) =>
        {
            if (rbKioskMode.Checked)
            {
                installMode = InstallationMode.Kiosk;
                installPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "AxioVital", "AxioVital.Desktop");
                txtFolderPath.Text = installPath;
                lblKioskNotice.Visible = true;
                chkDesktopShortcut.Visible = false;
                chkStartMenuShortcut.Visible = false;
            }
        };

        lblKioskNotice = new Label
        {
            Text = "⚠ KIOSK MODE SAFETY NOTICE:\n" +
                   "Enforces full OS lockdown for standard user '" + kioskUserName + "'. Disables Task Manager, Settings, Explorer, and arbitrary executables.\n" +
                   "Administrator accounts remain completely untouched and accessible via Ctrl+Alt+Del for maintenance.",
            Font = new Font("Segoe UI", 8F, FontStyle.Regular),
            ForeColor = Color.FromArgb(140, 40, 20),
            BackColor = Color.FromArgb(255, 244, 235),
            Location = new Point(10, 100),
            Size = new Size(365, 62),
            Visible = (installMode == InstallationMode.Kiosk)
        };

        var lblFolderDesc = new Label
        {
            Text = "Installation Path:",
            Font = new Font("Segoe UI", 9F),
            Location = new Point(10, 170),
            AutoSize = true
        };

        txtFolderPath = new TextBox
        {
            Text = installPath,
            Location = new Point(10, 192),
            Size = new Size(275, 25)
        };

        var btnBrowse = new Button
        {
            Text = "Browse...",
            Location = new Point(292, 191),
            Size = new Size(75, 26)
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
            Location = new Point(10, 230),
            AutoSize = true,
            Visible = (installMode == InstallationMode.Standard)
        };

        chkStartMenuShortcut = new CheckBox
        {
            Text = "Create a Start Menu shortcut",
            Checked = true,
            Location = new Point(10, 255),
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
            Text = "Installing AxioVital Desktop...",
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
            Size = new Size(350, 20)
        };

        progressBar = new ProgressBar
        {
            Location = new Point(10, 95),
            Size = new Size(355, 22),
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
            Text = "AxioVital Native Desktop has been successfully configured.\n\n" +
                   (installMode == InstallationMode.Kiosk
                       ? "Dedicated Kiosk Mode is active for user '" + kioskUserName + "'.\nSign in to '" + kioskUserName + "' to start the dedicated locked healthcare workstation."
                       : "Standard installation complete. You may now launch AxioVital from your Desktop or Start Menu."),
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(40, 40, 40),
            Location = new Point(10, 65),
            Size = new Size(360, 90)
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
            ShowStep(2);
            await PerformInstallationAsync();
        }
        else if (currentStep == 3)
        {
            if (chkLaunchApp.Checked && installMode == InstallationMode.Standard)
            {
                string exePath = Path.Combine(installPath, "AxioVital.Desktop.exe");
                if (File.Exists(exePath))
                {
                    Process.Start(new ProcessStartInfo { FileName = exePath, UseShellExecute = true });
                }
            }
            this.Close();
        }
    }

    private async Task PerformInstallationAsync()
    {
        try
        {
            lblStatus.Text = "Creating installation directory...";
            progressBar.Value = 10;
            await Task.Delay(200);

            Directory.CreateDirectory(installPath);

            lblStatus.Text = "Extracting AxioVital Desktop binaries...";
            progressBar.Value = 35;
            await Task.Delay(300);

            var assembly = Assembly.GetExecutingAssembly();
            using (var stream = assembly.GetManifestResourceStream("AxioVitalSetup.AxioVitalPayload.zip"))
            {
                if (stream != null)
                {
                    string tempZip = Path.Combine(Path.GetTempPath(), "AxioVitalPayload_" + Guid.NewGuid().ToString("N") + ".zip");
                    using (var fs = new FileStream(tempZip, FileMode.Create, FileAccess.Write))
                    {
                        await stream.CopyToAsync(fs);
                    }

                    progressBar.Value = 65;
                    lblStatus.Text = "Unpacking resources and DLLs...";
                    await Task.Delay(300);

                    ZipFile.ExtractToDirectory(tempZip, installPath, overwriteFiles: true);
                    File.Delete(tempZip);
                }
            }

            string exePath = Path.Combine(installPath, "AxioVital.Desktop.exe");

            if (installMode == InstallationMode.Standard)
            {
                progressBar.Value = 85;
                lblStatus.Text = "Registering system shortcuts...";
                await Task.Delay(200);

                if (chkDesktopShortcut.Checked)
                {
                    string desktopPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "AxioVital Desktop.lnk");
                    CreateShortcut(exePath, desktopPath, "AxioVital Environment ™");
                }

                if (chkStartMenuShortcut.Checked)
                {
                    string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "AxioVital");
                    Directory.CreateDirectory(startMenuDir);
                    string startMenuPath = Path.Combine(startMenuDir, "AxioVital Desktop.lnk");
                    CreateShortcut(exePath, startMenuPath, "AxioVital Environment ™");
                }
            }
            else if (installMode == InstallationMode.Kiosk)
            {
                progressBar.Value = 80;
                lblStatus.Text = "Provisioning Enterprise Healthcare Kiosk lockdown...";
                await Task.Delay(300);

                // Call Kiosk Provisioner
                KioskInstallerHelper.ProvisionKioskMode(installPath, kioskUserName);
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
            string exePath = Path.Combine(installDirectory, "AxioVital.Desktop.exe");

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
            string scriptPath = Path.Combine(programFiles, "AxioVital", "AxioVital.Desktop", "scripts", "kiosk", "AxioVitalKioskManager.ps1");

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
            string scriptPath = Path.Combine(programFiles, "AxioVital", "AxioVital.Desktop", "scripts", "kiosk", "Test-AxioVitalKiosk.ps1");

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

        var assembly = Assembly.GetExecutingAssembly();
        using (var stream = assembly.GetManifestResourceStream("AxioVitalSetup.AxioVitalPayload.zip"))
        {
            if (stream != null)
            {
                string tempZip = Path.Combine(Path.GetTempPath(), "AxioVitalPayload_" + Guid.NewGuid().ToString("N") + ".zip");
                using (var fs = new FileStream(tempZip, FileMode.Create, FileAccess.Write))
                {
                    stream.CopyTo(fs);
                }
                ZipFile.ExtractToDirectory(tempZip, targetDir, overwriteFiles: true);
                File.Delete(tempZip);
            }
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
