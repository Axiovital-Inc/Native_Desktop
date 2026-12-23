using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AxioVital.App.ViewModels;
using AxioVital.Application.Contracts;
using AxioVital.Domain.Models;

namespace AxioVital.App.Views;

public partial class MainShellView : UserControl
{
    public MainShellViewModel ViewModel => (MainShellViewModel)DataContext;

    public MainShellView()
    {
        InitializeComponent();
        this.Loaded += MainShellView_Loaded;

        // Wire child view dialog events
        PatientListViewControl.PatientSelected += (s, patient) =>
        {
            PatientProfileViewControl.LoadPatient(patient);
            FileManagerViewControl.SetPatientContext(patient.FullName, patient.MedicalRecordNumber, patient.Id);
            ViewModel.SelectTab("PatientProfile");
        };

        PatientListViewControl.NewPatientRequested += (s, e) =>
        {
            NewPatientDialogControl.Visibility = Visibility.Visible;
        };

        NewPatientDialogControl.Closed += (s, e) =>
        {
            NewPatientDialogControl.Visibility = Visibility.Collapsed;
        };

        NewPatientDialogControl.PatientCreated += async (s, p) =>
        {
            await PatientListViewControl.LoadPatientsAsync();
            PatientProfileViewControl.LoadPatient(p);
            ViewModel.SelectTab("PatientProfile");
        };

        PatientProfileViewControl.BedTransferRequested += (s, e) =>
        {
            BedTransferDialogControl.Visibility = Visibility.Visible;
        };

        BedTransferDialogControl.Closed += (s, e) =>
        {
            BedTransferDialogControl.Visibility = Visibility.Collapsed;
        };

        PatientProfileViewControl.NewEncounterRequested += (s, e) =>
        {
            ViewEncounterDialogControl.Visibility = Visibility.Visible;
        };

        ViewEncounterDialogControl.Closed += (s, e) =>
        {
            ViewEncounterDialogControl.Visibility = Visibility.Collapsed;
        };

        PatientProfileViewControl.NewNoteRequested += (s, e) =>
        {
            MessageBox.Show("Clinical Progress Note Editor opened.", "Clinical Note", MessageBoxButton.OK, MessageBoxImage.Information);
        };

        MaintenanceOverlayControl.Closed += (s, e) =>
        {
            MaintenanceOverlayControl.Visibility = Visibility.Collapsed;
        };

        MaintenanceOverlayControl.ExitAppRequested += (s, e) =>
        {
            System.Windows.Application.Current.Shutdown();
        };
    }

    private void MainShellView_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainShellViewModel vm)
        {
            vm.PropertyChanged += Vm_PropertyChanged;
            UpdateViewVisibility(vm.ActiveViewKey);
        }
    }

    private void Vm_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainShellViewModel.ActiveViewKey) && DataContext is MainShellViewModel vm)
        {
            UpdateViewVisibility(vm.ActiveViewKey);
        }
    }

    public void FocusSearchBox()
    {
        HeaderSearchBox.FocusSearchBox();
    }

    public void OpenMaintenanceOverlay()
    {
        MaintenanceOverlayControl.Visibility = Visibility.Visible;
    }

    private void UpdateViewVisibility(string activeKey)
    {
        PatientProfileViewControl.Visibility = (activeKey == "PatientProfile") ? Visibility.Visible : Visibility.Collapsed;
        PatientListViewControl.Visibility = (activeKey == "PatientList") ? Visibility.Visible : Visibility.Collapsed;
        FileManagerViewControl.Visibility = (activeKey == "FileManager") ? Visibility.Visible : Visibility.Collapsed;
        CarePathwaysViewControl.Visibility = (activeKey == "CarePathways") ? Visibility.Visible : Visibility.Collapsed;
        SchedulerViewControl.Visibility = (activeKey == "Scheduler") ? Visibility.Visible : Visibility.Collapsed;
        LabsViewControl.Visibility = (activeKey == "Labs") ? Visibility.Visible : Visibility.Collapsed;
        MessageCenterViewControl.Visibility = (activeKey == "MessageCenter") ? Visibility.Visible : Visibility.Collapsed;
        OngoingActivitiesViewControl.Visibility = (activeKey == "OngoingActivities") ? Visibility.Visible : Visibility.Collapsed;
        AnalyticsViewControl.Visibility = (activeKey == "Analytics") ? Visibility.Visible : Visibility.Collapsed;
        GrowthChartViewControl.Visibility = (activeKey == "GrowthChart") ? Visibility.Visible : Visibility.Collapsed;
        HistoriesChartViewControl.Visibility = (activeKey == "HistoriesChart") ? Visibility.Visible : Visibility.Collapsed;
        PhysicianHandoffViewControl.Visibility = (activeKey == "PhysicianHandoff") ? Visibility.Visible : Visibility.Collapsed;
        DischargeListViewControl.Visibility = (activeKey == "DischargeList") ? Visibility.Visible : Visibility.Collapsed;
        ReferralsTransferViewControl.Visibility = (activeKey == "ReferralsTransfer") ? Visibility.Visible : Visibility.Collapsed;
        QualityMeasuresViewControl.Visibility = (activeKey == "QualityMeasures") ? Visibility.Visible : Visibility.Collapsed;
        UpToDateViewControl.Visibility = (activeKey == "UpToDate") ? Visibility.Visible : Visibility.Collapsed;
        DeveloperPanelViewControl.Visibility = (activeKey == "DeveloperPanel") ? Visibility.Visible : Visibility.Collapsed;
        NotificationsViewControl.Visibility = (activeKey == "Notifications") ? Visibility.Visible : Visibility.Collapsed;
        CustomisedViewControl.Visibility = (activeKey == "Customised") ? Visibility.Visible : Visibility.Collapsed;
        PatientDashboardViewControl.Visibility = (activeKey == "PatientDashboard") ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Tab_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is MainTabItem tab)
        {
            ViewModel.SelectTab(tab.Id);
        }
    }

    private void BtnCloseTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tabId)
        {
            ViewModel.CloseTab(tabId);
        }
    }

    private void HeaderSearchBox_SearchSubmitted(object sender, RoutedEventArgs e)
    {
        ViewModel.ExecuteSearch(HeaderSearchBox.Query);
    }

    private void BtnSettings_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.OpenTab("Customised");
    }
}

