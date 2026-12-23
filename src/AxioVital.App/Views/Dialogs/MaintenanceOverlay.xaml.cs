using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using AxioVital.Application.Interfaces;

namespace AxioVital.App.Views.Dialogs;

public partial class MaintenanceOverlay : UserControl
{
    public event EventHandler? Unlocked;
    public event EventHandler? Closed;
    public event EventHandler? ExitAppRequested;

    public MaintenanceOverlay()
    {
        InitializeComponent();
        this.Loaded += (s, e) =>
        {
            MaintenancePasswordInput.Password = string.Empty;
            MaintenanceStatusText.Visibility = Visibility.Collapsed;
            MaintenancePasswordInput.Focus();
        };
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void BtnExitApp_Click(object sender, RoutedEventArgs e)
    {
        ExitAppRequested?.Invoke(this, EventArgs.Empty);
    }

    private void BtnUnlock_Click(object sender, RoutedEventArgs e)
    {
        VerifyAndUnlock();
    }

    private void MaintenancePasswordInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            VerifyAndUnlock();
        }
        else if (e.Key == Key.Escape)
        {
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void VerifyAndUnlock()
    {
        var maintenanceService = App.Services?.GetService<IMaintenanceSecurityService>();
        if (maintenanceService == null)
        {
            Unlocked?.Invoke(this, EventArgs.Empty);
            Closed?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (maintenanceService.IsLockedOut)
        {
            MaintenanceStatusText.Text = $"Workstation locked out due to failed attempts until {maintenanceService.LockoutUntilUtc:HH:mm:ss} UTC.";
            MaintenanceStatusText.Visibility = Visibility.Visible;
            return;
        }

        bool success = maintenanceService.VerifyMaintenanceCredential(MaintenancePasswordInput.Password);
        if (success)
        {
            Unlocked?.Invoke(this, EventArgs.Empty);
            Closed?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            MaintenanceStatusText.Text = $"Authentication failed. {maintenanceService.RemainingAttempts} attempts remaining before temporary lockout.";
            MaintenanceStatusText.Visibility = Visibility.Visible;
            MaintenancePasswordInput.SelectAll();
        }
    }
}

