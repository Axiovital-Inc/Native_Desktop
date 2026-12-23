using System.Collections.ObjectModel;
using System.Windows.Controls;
using AxioVital.Domain.Models;

namespace AxioVital.App.Views;

public partial class OngoingActivitiesView : UserControl
{
    public ObservableCollection<OngoingActivityItem> Activities { get; } = new();

    public OngoingActivitiesView()
    {
        InitializeComponent();
        ActivitiesGrid.ItemsSource = Activities;
        LoadDefaultActivities();
    }

    private void LoadDefaultActivities()
    {
        Activities.Clear();
        Activities.Add(new OngoingActivityItem
        {
            Location = "ICU-04B",
            PatientName = "Holden, James",
            PatientSubInfo = "MRN-0010492 • 42M",
            PhysicianContact = "Dr. Herman Stewart, MD",
            Diagnosis = "Post-PCI Telemetry Monitoring & IV Infusion Verification"
        });

        Activities.Add(new OngoingActivityItem
        {
            Location = "3W-14",
            PatientName = "Nagata, Naomi",
            PatientSubInfo = "MRN-0010493 • 39F",
            PhysicianContact = "Dr. R. Sharma, MD",
            Diagnosis = "Sliding Scale Insulin Administration & Capillary Blood Glucose"
        });

        Activities.Add(new OngoingActivityItem
        {
            Location = "PRE-OP-02",
            PatientName = "Burton, Amos",
            PatientSubInfo = "MRN-0010494 • 44M",
            PhysicianContact = "Dr. K. Iyer, MD",
            Diagnosis = "Pre-operative Chlorhexidine Skin Preparation & IV Line Placement"
        });
    }
}

