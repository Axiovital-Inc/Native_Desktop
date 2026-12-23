using System.Windows;
using System.Windows.Controls;

namespace AxioVital.App.Views;

public partial class CarePathwaysView : UserControl
{
    public CarePathwaysView()
    {
        InitializeComponent();
    }

    private void BtnAssignPathway_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Care Pathway Assignment Catalog opened.", "Care Pathways", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}

