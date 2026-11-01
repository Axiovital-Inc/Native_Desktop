using AxioVital.Desktop.Models.Contracts;
using AxioVital.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Linq;

namespace AxioVital.Desktop.Views;

/// <summary>
/// Bed Transfer modal popup view for patient room and ward transfers.
/// </summary>
public sealed partial class BedTransferView : UserControl
{
    public event EventHandler? CloseRequested;
    public event EventHandler? TransferSaved;

    private readonly IBedClientService? _bedClientService;
    private readonly IPatientClientService? _patientClientService;

    public BedTransferView() : this(null, null)
    {
    }

    public BedTransferView(IBedClientService? bedClientService, IPatientClientService? patientClientService)
    {
        _bedClientService = bedClientService;
        _patientClientService = patientClientService;
        this.InitializeComponent();
        SetCurrentDateTime();
    }

    public void SetCurrentDateTime()
    {
        if (TransferDateBox != null)
        {
            TransferDateBox.Text = DateTime.Now.ToString("MM/dd/yyyy");
        }
        if (TransferTimeBox != null)
        {
            TransferTimeBox.Text = DateTime.Now.ToString("HHmm");
        }
    }

    public void SetPatient(string patientId, string patientName, string department = "General Medicine", string currentWard = "General Ward A")
    {
        if (PatientIdBox != null)
        {
            PatientIdBox.Text = string.IsNullOrWhiteSpace(patientId) ? "TTPTEST" : patientId;
        }
        if (PatientNameBox != null)
        {
            PatientNameBox.Text = string.IsNullOrWhiteSpace(patientName) ? "PATIENT02" : patientName;
        }
        if (CurrentDepartmentCombo != null && !string.IsNullOrWhiteSpace(department))
        {
            foreach (ComboBoxItem item in CurrentDepartmentCombo.Items)
            {
                if (string.Equals(item.Content?.ToString(), department, StringComparison.OrdinalIgnoreCase))
                {
                    CurrentDepartmentCombo.SelectedItem = item;
                    break;
                }
            }
        }
    }

    private async void OnSaveClicked(object sender, RoutedEventArgs e)
    {
        if (ErrorMessageText != null)
        {
            ErrorMessageText.Visibility = Visibility.Collapsed;
            ErrorMessageText.Text = string.Empty;
        }

        var patientIdStr = PatientIdBox?.Text?.Trim() ?? string.Empty;
        var patientName = PatientNameBox?.Text?.Trim() ?? string.Empty;
        var performedBy = PerformedByBox?.Text?.Trim() ?? "Attending Nurse";
        var fromDept = (CurrentDepartmentCombo?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "General Medicine";
        var transferType = (TransferTypeCombo?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Within Hospital";
        var toDept = (NewDepartmentCombo?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Cardiology";
        var toWard = (NewWardCombo?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Cardiac Ward - 1";

        if (string.IsNullOrWhiteSpace(patientIdStr))
        {
            ShowError("Patient ID is required for bed transfer.");
            return;
        }

        var bedService = _bedClientService ?? App.Services?.GetService<IBedClientService>();
        if (bedService != null)
        {
            SaveButton.IsEnabled = false;
            try
            {
                Guid patientGuid = Guid.Empty;
                if (!Guid.TryParse(patientIdStr, out patientGuid))
                {
                    var patientService = _patientClientService ?? App.Services?.GetService<IPatientClientService>();
                    if (patientService != null)
                    {
                        var patients = await patientService.GetPatientsAsync(patientIdStr);
                        var match = patients.FirstOrDefault(p => string.Equals(p.MedicalRecordNumber, patientIdStr, StringComparison.OrdinalIgnoreCase));
                        if (match != null)
                        {
                            patientGuid = match.Id;
                        }
                    }
                }

                if (patientGuid != Guid.Empty)
                {
                    var req = new CreateBedTransferRequest
                    {
                        PatientId = patientGuid,
                        PatientMrn = patientIdStr,
                        PerformedBy = performedBy,
                        TransferType = transferType,
                        FromDepartment = fromDept,
                        ToDepartment = toDept,
                        ToWard = toWard,
                        Notes = $"Transferred from {fromDept} to {toDept}/{toWard} by {performedBy}."
                    };

                    var res = await bedService.TransferBedAsync(req);
                    if (!res.IsSuccess)
                    {
                        ShowError(res.ErrorMessage ?? "Failed to save bed transfer on backend.");
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Unable to complete transfer: {ex.Message}");
                return;
            }
            finally
            {
                SaveButton.IsEnabled = true;
            }
        }

        TransferSaved?.Invoke(this, EventArgs.Empty);
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private void ShowError(string message)
    {
        if (ErrorMessageText != null)
        {
            ErrorMessageText.Text = message;
            ErrorMessageText.Visibility = Visibility.Visible;
        }
    }

    private void OnCancelClicked(object sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}
