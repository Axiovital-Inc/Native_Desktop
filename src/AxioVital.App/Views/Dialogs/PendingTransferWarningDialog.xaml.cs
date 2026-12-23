using System;
using System.Windows;
using System.Windows.Controls;

namespace AxioVital.App.Views.Dialogs;

public partial class PendingTransferWarningDialog : UserControl
{
    public event EventHandler? Closed;

    public PendingTransferWarningDialog()
    {
        InitializeComponent();
    }

    private void BtnDismiss_Click(object sender, RoutedEventArgs e)
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void BtnViewOrder_Click(object sender, RoutedEventArgs e)
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }
}

