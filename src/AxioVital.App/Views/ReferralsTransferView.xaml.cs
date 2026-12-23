using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using AxioVital.Domain.Models;

namespace AxioVital.App.Views;

public partial class ReferralsTransferView : UserControl
{
    public ObservableCollection<ReferralTransferPatientItem> Transfers { get; } = new();

    public ReferralsTransferView()
    {
        InitializeComponent();
        TransfersGrid.ItemsSource = Transfers;
        LoadDefaultTransfers();
    }

    private void LoadDefaultTransfers()
    {
        Transfers.Clear();

        Transfers.Add(new ReferralTransferPatientItem
        {
            TransferType = "Tertiary Transfer",
            Priority = "URGENT",
            PatientName = "Burton, Amos",
            SendingFacility = "AxioVital Memorial Community",
            ReceivingFacility = "AxioVital Academic Medical Center",
            AttendingPhysician = "Dr. K. Iyer, MD",
            TransferDate = "Today, 18:00 EST",
            StatusBadgeText = "Bed Confirmed",
            Reason = "Specialized hepatobiliary surgical evaluation and critical care bed reservation."
        });

        Transfers.Add(new ReferralTransferPatientItem
        {
            TransferType = "Step-Down Rehab",
            Priority = "Routine",
            PatientName = "Draper, Roberta",
            SendingFacility = "AxioVital Academic Medical Center",
            ReceivingFacility = "Boston Regional Cardiac Rehab Center",
            AttendingPhysician = "Dr. Herman Stewart, MD",
            TransferDate = "Tomorrow, 11:00 EST",
            StatusBadgeText = "Transport Dispatched",
            Reason = "Phase II inpatient cardiac exercise telemetry and recovery program."
        });

        Transfers.Add(new ReferralTransferPatientItem
        {
            TransferType = "Specialist Consult",
            Priority = "Routine",
            PatientName = "Nagata, Naomi",
            SendingFacility = "AxioVital Ambulatory Clinic",
            ReceivingFacility = "Metropolitan Endocrinology Institute",
            AttendingPhysician = "Dr. R. Sharma, MD",
            TransferDate = "In 3 Days",
            StatusBadgeText = "Pending Approval",
            Reason = "Complex insulin pump optimization and continuous glucose telemetry evaluation."
        });
    }

    private void BtnNewTransfer_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Inter-Facility Transfer Coordinator Form opened.", "Transfer Request", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}

