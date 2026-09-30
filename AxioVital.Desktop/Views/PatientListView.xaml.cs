using AxioVital.Desktop.Models.Contracts;
using AxioVital.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace AxioVital.Desktop.Views;

public class PatientSelectedEventArgs : EventArgs
{
    public string PatientName { get; set; } = string.Empty;
    public PatientDto? Patient { get; set; }
}

public sealed partial class PatientListView : UserControl
{
    public event EventHandler<PatientSelectedEventArgs>? PatientSelected;
    public event EventHandler? NewPatientRequested;

    public ObservableCollection<PatientDto> Patients { get; } = new();

    public PatientListView()
    {
        this.InitializeComponent();
        this.Loaded += async (s, e) => await LoadPatientsAsync();
    }

    public async Task LoadPatientsAsync()
    {
        try
        {
            var patientService = App.Services?.GetService<IPatientClientService>();
            if (patientService == null) return;

            var list = await patientService.GetPatientsAsync();
            Patients.Clear();

            if (list != null && list.Count > 0)
            {
                foreach (var p in list)
                {
                    Patients.Add(p);
                }

                if (TotalPatientsText != null)
                {
                    TotalPatientsText.Text = $"Total Patients: {Patients.Count}";
                }

                if (PatientsItemsControl != null)
                {
                    PatientsItemsControl.ItemsSource = Patients;
                    PatientsItemsControl.Visibility = Visibility.Visible;
                }
                if (FallbackStaticRows != null) FallbackStaticRows.Visibility = Visibility.Collapsed;
            }
            else
            {
                if (TotalPatientsText != null)
                {
                    TotalPatientsText.Text = "Total Patients: 0";
                }

                if (PatientsItemsControl != null) PatientsItemsControl.Visibility = Visibility.Collapsed;
                if (FallbackStaticRows != null) FallbackStaticRows.Visibility = Visibility.Visible;
            }
        }
        catch
        {
            if (FallbackStaticRows != null) FallbackStaticRows.Visibility = Visibility.Visible;
        }
    }

    private async void OnRefreshClick(object sender, RoutedEventArgs e)
    {
        await LoadPatientsAsync();
    }

    private void OnNewPatientClick(object sender, RoutedEventArgs e)
    {
        NewPatientRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnPatientNamePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        string patientName = "JOHN DOE";
        PatientDto? patientDto = null;

        if (sender is FrameworkElement fe && fe.DataContext is PatientDto dto)
        {
            patientDto = dto;
            patientName = dto.FullName;
        }
        else if (sender is TextBlock tb && !string.IsNullOrWhiteSpace(tb.Text))
        {
            patientName = tb.Text.Trim();
        }

        PatientSelected?.Invoke(this, new PatientSelectedEventArgs
        {
            PatientName = patientName,
            Patient = patientDto
        });
    }
}
