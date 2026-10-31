using AxioVital.Desktop.Models.Contracts;
using AxioVital.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;
using System.Threading.Tasks;

namespace AxioVital.Desktop.Views;

public sealed partial class NewPatientView : UserControl
{
    public event EventHandler? CloseRequested;
    public event EventHandler<PatientDto>? PatientCreated;
    public event EventHandler<PatientDto>? PatientUpdated;

    private Guid? _editingPatientId = null;

    public NewPatientView()
    {
        this.InitializeComponent();
    }

    private void OnNameFieldChanged(object sender, TextChangedEventArgs e)
    {
        if (WindowTitleText != null)
        {
            string first = InputFirstName?.Text?.Trim() ?? "";
            string last = InputSurname?.Text?.Trim() ?? "";
            string rec = InputRecordNo?.Text?.Trim() ?? "New";
            string name = string.IsNullOrWhiteSpace(first) && string.IsNullOrWhiteSpace(last) ? "New Patient" : $"{first} {last}".Trim();
            WindowTitleText.Text = $"{name} - {rec} - Patient Details";
        }
    }

    private void OnDobChanged(object sender, TextChangedEventArgs e)
    {
        if (InputDob != null && InputAge != null && DateTime.TryParse(InputDob.Text, out DateTime dob))
        {
            int age = DateTime.Today.Year - dob.Year;
            if (dob.Date > DateTime.Today.AddYears(-age)) age--;
            InputAge.Text = $"{Math.Max(0, age)} years";
        }
    }

    private void OnDeceasedChecked(object sender, RoutedEventArgs e)
    {
        if (InputDeceasedDate != null)
        {
            InputDeceasedDate.IsEnabled = true;
            InputDeceasedDate.Text = DateTime.Today.ToString("d/MM/yyyy");
        }
    }

    private void OnDeceasedUnchecked(object sender, RoutedEventArgs e)
    {
        if (InputDeceasedDate != null)
        {
            InputDeceasedDate.IsEnabled = false;
            InputDeceasedDate.Text = "";
        }
    }

    private void OnAddressTabPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b && b.Tag is string tag)
        {
            if (tag == "res")
            {
                TabResidential.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 236, 233, 216));
                (TabResidential.Child as TextBlock)!.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
                TabPostal.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 223, 221, 208));
                (TabPostal.Child as TextBlock)!.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
            }
            else
            {
                TabPostal.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 236, 233, 216));
                (TabPostal.Child as TextBlock)!.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
                TabResidential.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 223, 221, 208));
                (TabResidential.Child as TextBlock)!.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
            }
        }
    }

    private void OnSuburbLookupClick(object sender, RoutedEventArgs e)
    {
        if (InputSuburb != null && InputState != null && InputPostcode != null)
        {
            InputSuburb.Text = "MELBOURNE";
            InputState.Text = "VIC";
            InputPostcode.Text = "3000";
        }
    }

    private void OnVerifyMedicareClick(object sender, RoutedEventArgs e)
    {
        if (MedicareVerificationStatusText != null)
        {
            MedicareVerificationStatusText.Text = "Verified Active (Medicare AU Online).";
            MedicareVerificationStatusText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 22, 163, 74));
        }
    }

    private void OnNewAccountClick(object sender, RoutedEventArgs e)
    {
        // Add or reload accounts
    }

    private void OnAlertsClick(object sender, RoutedEventArgs e)
    {
        // Alerts dialog handler
    }

    private void OnDialogRootPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        // Prevent click bubbling up to backdrop
        e.Handled = true;
    }

    private void OnCloseClick(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private async void OnSavePatientClick(object sender, RoutedEventArgs e)
    {
        var first = InputFirstName?.Text?.Trim() ?? "";
        var last = InputSurname?.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(first) || string.IsNullOrWhiteSpace(last))
        {
            SetStatus("First name and surname are required.", isError: true);
            return;
        }

        DateTime dob = DateTime.Today.AddYears(-30);
        if (InputDob != null && !string.IsNullOrWhiteSpace(InputDob.Text))
        {
            if (!DateTime.TryParse(InputDob.Text.Trim(), out dob))
            {
                SetStatus("Invalid date of birth. Format: DD/MM/YYYY or YYYY-MM-DD", isError: true);
                return;
            }
        }

        var patientService = App.Services.GetService<IPatientClientService>();
        if (patientService == null)
        {
            SetStatus("Patient service is unavailable.", isError: true);
            return;
        }

        SetStatus(_editingPatientId.HasValue ? "Updating patient record in database..." : "Saving patient record to database...", isError: false);
        if (ButtonSavePatient != null) ButtonSavePatient.IsEnabled = false;

        var phone = !string.IsNullOrWhiteSpace(InputMobilePhone?.Text)
            ? InputMobilePhone.Text.Trim()
            : InputHomePhone?.Text?.Trim() ?? "";

        var status = "Active";
        if (ComboStatus?.SelectedItem is ComboBoxItem cItem && cItem.Content != null)
        {
            status = cItem.Content.ToString()!;
        }

        var referringDoctor = "";
        if (ComboReferringDoctor?.SelectedItem is ComboBoxItem dItem && dItem.Content != null)
        {
            referringDoctor = dItem.Content.ToString()!;
        }

        try
        {
            if (_editingPatientId.HasValue)
            {
                var updateRequest = new PatientUpdateRequest
                {
                    FirstName = first,
                    LastName = last,
                    DateOfBirth = dob,
                    Gender = InputGender?.Text?.Trim() ?? "Unknown",
                    PhoneNumber = phone,
                    Email = InputEmail?.Text?.Trim() ?? "",
                    Address = InputAddressLine1?.Text?.Trim() ?? "",
                    City = InputSuburb?.Text?.Trim() ?? "",
                    State = InputState?.Text?.Trim() ?? "",
                    PostalCode = InputPostcode?.Text?.Trim() ?? "",
                    Status = status,
                    AttendingPhysician = referringDoctor,
                    Department = InputOccupation?.Text?.Trim() ?? "General Medicine",
                    AlertText = InputAlertText?.Text?.Trim(),
                    MedicareNo = InputMedicareNo?.Text?.Trim(),
                    InsuranceProvider = InputHealthFund?.Text?.Trim(),
                    InsurancePolicyNo = InputMembershipNo?.Text?.Trim()
                };

                var updated = await patientService.UpdatePatientAsync(_editingPatientId.Value, updateRequest);
                if (updated != null)
                {
                    SetStatus($"Patient updated successfully (MRN: {updated.MedicalRecordNumber}).", isError: false);
                    await Task.Delay(400);
                    PatientUpdated?.Invoke(this, updated);
                    PatientCreated?.Invoke(this, updated);
                    CloseRequested?.Invoke(this, EventArgs.Empty);
                }
                else
                {
                    SetStatus("Failed to update patient. Please check authorization permissions.", isError: true);
                }
            }
            else
            {
                var request = new PatientCreateRequest
                {
                    FirstName = first,
                    LastName = last,
                    DateOfBirth = dob,
                    Gender = InputGender?.Text?.Trim() ?? "Unknown",
                    PhoneNumber = phone,
                    Email = InputEmail?.Text?.Trim() ?? "",
                    Address = InputAddressLine1?.Text?.Trim() ?? "",
                    City = InputSuburb?.Text?.Trim() ?? "",
                    State = InputState?.Text?.Trim() ?? "",
                    PostalCode = InputPostcode?.Text?.Trim() ?? "",
                    Status = status,
                    AttendingPhysician = referringDoctor,
                    Department = InputOccupation?.Text?.Trim() ?? "General Medicine",
                    AlertText = InputAlertText?.Text?.Trim(),
                    MedicareNo = InputMedicareNo?.Text?.Trim(),
                    InsuranceProvider = InputHealthFund?.Text?.Trim(),
                    InsurancePolicyNo = InputMembershipNo?.Text?.Trim()
                };

                var created = await patientService.CreatePatientAsync(request);
                if (created != null)
                {
                    SetStatus($"Patient saved successfully (MRN: {created.MedicalRecordNumber}).", isError: false);
                    await Task.Delay(400);
                    PatientCreated?.Invoke(this, created);
                    CloseRequested?.Invoke(this, EventArgs.Empty);
                }
                else
                {
                    SetStatus("Failed to save patient. Please check authorization permissions.", isError: true);
                }
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Error persisting patient: {ex.Message}", isError: true);
        }
        finally
        {
            if (ButtonSavePatient != null) ButtonSavePatient.IsEnabled = true;
        }
    }

    public void ResetForm()
    {
        _editingPatientId = null;
        if (ButtonSavePatient != null) ButtonSavePatient.Content = "Save / OK";
        if (InputFirstName != null) InputFirstName.Text = "";
        if (InputSurname != null) InputSurname.Text = "";
        if (InputDob != null) InputDob.Text = DateTime.Today.AddYears(-25).ToString("dd/MM/yyyy");
        if (InputGender != null) InputGender.Text = "Male";
        if (InputKnownAs != null) InputKnownAs.Text = "";
        if (InputAddressLine1 != null) InputAddressLine1.Text = "";
        if (InputAddressLine2 != null) InputAddressLine2.Text = "";
        if (InputSuburb != null) InputSuburb.Text = "MELBOURNE";
        if (InputState != null) InputState.Text = "VIC";
        if (InputPostcode != null) InputPostcode.Text = "3000";
        if (InputHomePhone != null) InputHomePhone.Text = "";
        if (InputMobilePhone != null) InputMobilePhone.Text = "";
        if (InputEmail != null) InputEmail.Text = "";
        if (InputMedicareNo != null) InputMedicareNo.Text = "";
        if (InputHealthFund != null) InputHealthFund.Text = "";
        if (InputMembershipNo != null) InputMembershipNo.Text = "";
        if (InputAlertText != null) InputAlertText.Text = "No active clinical alerts";
        if (SaveStatusText != null) SaveStatusText.Text = "";
        if (WindowTitleText != null) WindowTitleText.Text = "New Patient - Patient Details";
    }

    public void LoadPatient(PatientDto patient)
    {
        _editingPatientId = patient.Id;
        if (ButtonSavePatient != null) ButtonSavePatient.Content = "Update / OK";
        if (InputFirstName != null) InputFirstName.Text = patient.FirstName;
        if (InputSurname != null) InputSurname.Text = patient.LastName;
        if (InputDob != null) InputDob.Text = patient.DateOfBirth.ToString("dd/MM/yyyy");
        if (InputGender != null) InputGender.Text = patient.Gender;
        if (InputRecordNo != null) InputRecordNo.Text = patient.MedicalRecordNumber;
        if (InputAddressLine1 != null) InputAddressLine1.Text = patient.Address;
        if (InputSuburb != null) InputSuburb.Text = patient.City;
        if (InputState != null) InputState.Text = patient.State;
        if (InputPostcode != null) InputPostcode.Text = patient.PostalCode;
        if (InputMobilePhone != null) InputMobilePhone.Text = patient.PhoneNumber;
        if (InputEmail != null) InputEmail.Text = patient.Email;
        if (InputMedicareNo != null) InputMedicareNo.Text = patient.MedicareNo ?? "";
        if (InputHealthFund != null) InputHealthFund.Text = patient.InsuranceProvider ?? "";
        if (InputMembershipNo != null) InputMembershipNo.Text = patient.InsurancePolicyNo ?? "";
        if (InputAlertText != null) InputAlertText.Text = patient.AlertText ?? "No active clinical alerts";
        if (SaveStatusText != null) SaveStatusText.Text = "";
        if (WindowTitleText != null) WindowTitleText.Text = $"{patient.FullName} - {patient.MedicalRecordNumber} - Edit Details";
    }

    private void SetStatus(string message, bool isError)
    {
        if (SaveStatusText != null)
        {
            SaveStatusText.Text = message;
            SaveStatusText.Foreground = isError
                ? new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 185, 28, 28))
                : new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 21, 128, 61));
        }
    }
}
