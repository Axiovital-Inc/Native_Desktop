using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using AxioVital.Domain.Models;

namespace AxioVital.App.Views;

public partial class DischargeListView : UserControl
{
    public ObservableCollection<DischargePatientItem> Discharges { get; } = new();

    public DischargeListView()
    {
        InitializeComponent();
        DischargeGrid.ItemsSource = Discharges;
        LoadDefaultDischarges();
    }

    private void LoadDefaultDischarges()
    {
        Discharges.Clear();

        Discharges.Add(new DischargePatientItem
        {
            MRN = "MRN-0010495",
            PatientName = "Draper, Roberta",
            LocationUnit = "Telemetry Bed 08-A",
            AttendingPhysician = "Dr. Herman Stewart, MD",
            DischargeDateTime = "Today, 14:00 EST",
            DischargeSummaryStatus = "Signed & Complete",
            Disposition = "Home with Self-Care",
            PendingActionNote = "Pharmacy delivery of discharge prescriptions verified."
        });

        Discharges.Add(new DischargePatientItem
        {
            MRN = "MRN-0010493",
            PatientName = "Nagata, Naomi",
            LocationUnit = "Internal Med 3W-14",
            AttendingPhysician = "Dr. R. Sharma, MD",
            DischargeDateTime = "Tomorrow, 10:30 EST",
            DischargeSummaryStatus = "Draft in Progress",
            Disposition = "Outpatient Clinic Follow-up",
            PendingActionNote = "Pending morning fasting glucose verification."
        });

        Discharges.Add(new DischargePatientItem
        {
            MRN = "MRN-0010497",
            PatientName = "Miller, Josephus",
            LocationUnit = "Ambulatory Step-Down",
            AttendingPhysician = "Dr. K. Iyer, MD",
            DischargeDateTime = "Today, 16:30 EST",
            DischargeSummaryStatus = "Signed & Complete",
            Disposition = "Home Health Physical Therapy",
            PendingActionNote = "Transportation arranged with patient family."
        });
    }

    private void BtnProcessDischarge_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Discharge Processing Wizard opened.", "Discharge Departure", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}

