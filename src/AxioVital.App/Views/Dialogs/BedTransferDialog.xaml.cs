using System;
using System.Windows;
using System.Windows.Controls;

namespace AxioVital.App.Views.Dialogs;

public partial class BedTransferDialog : UserControl
{
    public event EventHandler? Closed;
    public event EventHandler? TransferRequested;

    public BedTransferDialog()
    {
        InitializeComponent();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void BtnSubmit_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show($"Bed transfer request to '{TargetBedInput.Text}' submitted to hospital central bed board.", "Bed Transfer Submitted", MessageBoxButton.OK, MessageBoxImage.Information);
        TransferRequested?.Invoke(this, EventArgs.Empty);
        Closed?.Invoke(this, EventArgs.Empty);
    }
}

