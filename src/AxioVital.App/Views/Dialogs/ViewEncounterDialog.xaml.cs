using System;
using System.Windows;
using System.Windows.Controls;

namespace AxioVital.App.Views.Dialogs;

public partial class ViewEncounterDialog : UserControl
{
    public event EventHandler? Closed;

    public ViewEncounterDialog()
    {
        InitializeComponent();
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }
}

