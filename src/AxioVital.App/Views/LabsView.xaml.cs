using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using AxioVital.Domain.Models;

namespace AxioVital.App.Views;

public partial class LabsView : UserControl
{
    public ObservableCollection<LabOrderItem> LabOrders { get; } = new();

    public LabsView()
    {
        InitializeComponent();
        LabsGrid.ItemsSource = LabOrders;
        LoadDefaultLabs();
    }

    private void LoadDefaultLabs()
    {
        LabOrders.Clear();

        LabOrders.Add(new LabOrderItem
        {
            PatientName = "Holden, James",
            PlanName = "Troponin I High Sensitivity Assay",
            Action = "Ordered & Processed",
            DetailsDate = DateTime.Now.AddHours(-3).ToString("yyyy-MM-dd HH:mm"),
            Status = "Normal (< 0.04 ng/mL)",
            DetailsNotes = "Result: 0.01 ng/mL. Negative for myocardial necrosis."
        });

        LabOrders.Add(new LabOrderItem
        {
            PatientName = "Holden, James",
            PlanName = "Complete Blood Count (CBC) with Diff",
            Action = "Verified",
            DetailsDate = DateTime.Now.AddHours(-5).ToString("yyyy-MM-dd HH:mm"),
            Status = "Completed",
            DetailsNotes = "WBC: 7.2 k/uL, RBC: 4.8 M/uL, Hgb: 14.8 g/dL, Plt: 245 k/uL. Normal."
        });

        LabOrders.Add(new LabOrderItem
        {
            PatientName = "Nagata, Naomi",
            PlanName = "Hemoglobin A1c (HbA1c)",
            Action = "Verified",
            DetailsDate = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd HH:mm"),
            Status = "Completed",
            DetailsNotes = "Result: 6.8%. Fair glycemic control."
        });

        LabOrders.Add(new LabOrderItem
        {
            PatientName = "Burton, Amos",
            PlanName = "Comprehensive Metabolic Panel (CMP)",
            Action = "Specimen Received",
            DetailsDate = DateTime.Now.AddMinutes(-45).ToString("yyyy-MM-dd HH:mm"),
            Status = "Processing in Lab",
            DetailsNotes = "Electrolytes, BUN/Creatinine, AST, ALT, Total Bilirubin pending."
        });

        LabOrders.Add(new LabOrderItem
        {
            PatientName = "Draper, Roberta",
            PlanName = "Lipid Panel (Total, HDL, LDL, Triglycerides)",
            Action = "Scheduled",
            DetailsDate = DateTime.Now.AddDays(1).ToString("yyyy-MM-dd 08:00"),
            Status = "Fasting Required",
            DetailsNotes = "Fasting lipid panel ordered prior to outpatient discharge."
        });
    }

    private void BtnRefresh_Click(object sender, RoutedEventArgs e)
    {
        LoadDefaultLabs();
    }

    private void BtnNewLab_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Lab Order Entry Wizard launched.", "Labs", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}

