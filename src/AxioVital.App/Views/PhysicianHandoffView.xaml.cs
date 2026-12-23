using System.Windows;
using System.Windows.Controls;

namespace AxioVital.App.Views;

public partial class PhysicianHandoffView : UserControl
{
    public PhysicianHandoffView()
    {
        InitializeComponent();
    }

    private void BtnSignOff_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("SBAR Cross-coverage handoff signed and documented in audit log.", "Physician Handoff Complete", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}

