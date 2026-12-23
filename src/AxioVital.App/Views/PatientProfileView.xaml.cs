using System;
using System.Windows;
using System.Windows.Controls;
using AxioVital.Application.Contracts;

namespace AxioVital.App.Views;

public partial class PatientProfileView : UserControl
{
    public event EventHandler? BedTransferRequested;
    public event EventHandler? NewEncounterRequested;
    public event EventHandler? NewNoteRequested;

    public PatientProfileView()
    {
        InitializeComponent();
    }

    public void LoadPatient(PatientDto patient)
    {
        PatientNameText.Text = patient.FullName;
        MrnText.Text = patient.MedicalRecordNumber;
        DobText.Text = $"{patient.DateOfBirth:MM/dd/yyyy}";
        GenderText.Text = patient.Gender;
        PatientStatusText.Text = patient.Status;
        if (!string.IsNullOrWhiteSpace(patient.AttendingPhysician))
        {
            AttendingMdSidebarText.Text = patient.AttendingPhysician;
        }
    }

    private void ClinicalNavList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Navigation item selection logic
    }

    private void BtnBedTransfer_Click(object sender, RoutedEventArgs e)
    {
        BedTransferRequested?.Invoke(this, EventArgs.Empty);
    }

    private void BtnNewEncounter_Click(object sender, RoutedEventArgs e)
    {
        NewEncounterRequested?.Invoke(this, EventArgs.Empty);
    }

    private void BtnNewNote_Click(object sender, RoutedEventArgs e)
    {
        NewNoteRequested?.Invoke(this, EventArgs.Empty);
    }
}

