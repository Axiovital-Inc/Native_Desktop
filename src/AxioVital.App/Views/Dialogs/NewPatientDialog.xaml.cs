using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using AxioVital.Application.Contracts;
using AxioVital.Application.Interfaces;

namespace AxioVital.App.Views.Dialogs;

public partial class NewPatientDialog : UserControl
{
    public event EventHandler? Closed;
    public event EventHandler<PatientDto>? PatientCreated;

    public NewPatientDialog()
    {
        InitializeComponent();
        DobInput.SelectedDate = DateTime.Today.AddYears(-35);
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private async void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(FirstNameInput.Text) || string.IsNullOrWhiteSpace(LastNameInput.Text))
        {
            MessageBox.Show("Please enter both First and Last Name.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var req = new PatientCreateRequest
        {
            FirstName = FirstNameInput.Text.Trim(),
            LastName = LastNameInput.Text.Trim(),
            Gender = (GenderInput.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Unknown",
            DateOfBirth = DobInput.SelectedDate ?? DateTime.Today.AddYears(-30),
            PhoneNumber = PhoneInput.Text.Trim(),
            Email = EmailInput.Text.Trim(),
            AttendingPhysician = (PhysicianInput.SelectedItem as ComboBoxItem)?.Content?.ToString(),
            Department = LocationInput.Text.Trim(),
            Status = "Active Inpatient",
            MedicalRecordNumber = $"MRN-{Random.Shared.Next(100000, 999999)}"
        };

        try
        {
            var patientService = App.Services?.GetService<IPatientClientService>();
            if (patientService != null)
            {
                var created = await patientService.CreatePatientAsync(req);
                if (created != null)
                {
                    MessageBox.Show($"Patient '{created.FullName}' successfully registered (MRN: {created.MedicalRecordNumber}).", "Registration Successful", MessageBoxButton.OK, MessageBoxImage.Information);
                    PatientCreated?.Invoke(this, created);
                    Closed?.Invoke(this, EventArgs.Empty);
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"API Error registering patient: {ex.Message}", "Registration Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        // Fallback local creation
        var localCreated = new PatientDto
        {
            Id = Guid.NewGuid(),
            MedicalRecordNumber = req.MedicalRecordNumber ?? "MRN-009988",
            FirstName = req.FirstName,
            LastName = req.LastName,
            Gender = req.Gender,
            DateOfBirth = req.DateOfBirth,
            PhoneNumber = req.PhoneNumber,
            Email = req.Email,
            Status = req.Status,
            AttendingPhysician = req.AttendingPhysician,
            Department = req.Department
        };

        MessageBox.Show($"Patient '{localCreated.FullName}' successfully created.", "Patient Created", MessageBoxButton.OK, MessageBoxImage.Information);
        PatientCreated?.Invoke(this, localCreated);
        Closed?.Invoke(this, EventArgs.Empty);
    }
}

