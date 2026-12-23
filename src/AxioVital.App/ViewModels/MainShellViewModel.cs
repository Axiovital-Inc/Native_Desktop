using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using AxioVital.Application.Contracts;
using AxioVital.Application.Interfaces;
using AxioVital.Domain.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AxioVital.App.ViewModels;

public partial class MainShellViewModel : ViewModelBase
{
    private readonly IAuthenticationService _authService;
    private readonly IPatientClientService _patientService;
    private readonly IDocumentClientService _documentService;
    private readonly IMaintenanceSecurityService _maintenanceSecurityService;

    [ObservableProperty]
    private string _currentUserName = "System Administrator";

    [ObservableProperty]
    private string _currentUserRole = "Administrator";

    [ObservableProperty]
    private string _currentDomain = "PROD";

    [ObservableProperty]
    private string _activeViewKey = "PatientProfile";

    [ObservableProperty]
    private string _globalSearchQuery = string.Empty;

    [ObservableProperty]
    private bool _isSearchOpen;

    [ObservableProperty]
    private bool _isNewPatientOpen;

    [ObservableProperty]
    private bool _isBedTransferOpen;

    [ObservableProperty]
    private bool _isPendingTransferWarningOpen;

    [ObservableProperty]
    private bool _isViewEncounterOpen;

    [ObservableProperty]
    private bool _isMaintenanceConsoleOpen;

    [ObservableProperty]
    private bool _isMedicationPopupOpen;

    // Active patient context
    [ObservableProperty]
    private PatientDto? _currentPatient;

    public ObservableCollection<MainTabItem> OpenTabs { get; } = new();

    public Action? LogoutRequested { get; set; }

    public MainShellViewModel(
        IAuthenticationService authService,
        IPatientClientService patientService,
        IDocumentClientService documentService,
        IMaintenanceSecurityService maintenanceSecurityService)
    {
        _authService = authService;
        _patientService = patientService;
        _documentService = documentService;
        _maintenanceSecurityService = maintenanceSecurityService;

        Title = "AxioVital - Millennium Healthcare Platform";

        if (_authService.CurrentUser != null)
        {
            CurrentUserName = _authService.CurrentUser.FullName;
            CurrentUserRole = _authService.CurrentUser.Roles.FirstOrDefault() ?? "Clinician";
        }

        // Initialize default tabs
        InitializeDefaultTabs();
    }

    private void InitializeDefaultTabs()
    {
        OpenTabs.Clear();
        OpenTabs.Add(new MainTabItem { Id = "PatientProfile", Title = "Patient Profile", HeaderTitle = "PATIENT PROFILE", IsActive = true, IsCloseable = false });
        OpenTabs.Add(new MainTabItem { Id = "PatientList", Title = "Patient Directory", HeaderTitle = "PATIENT DIRECTORY", IsActive = false, IsCloseable = true });
        OpenTabs.Add(new MainTabItem { Id = "FileManager", Title = "File Manager", HeaderTitle = "MEDICAL DOCUMENTS", IsActive = false, IsCloseable = true });
        OpenTabs.Add(new MainTabItem { Id = "Scheduler", Title = "Scheduler", HeaderTitle = "CLINICAL SCHEDULER", IsActive = false, IsCloseable = true });
        OpenTabs.Add(new MainTabItem { Id = "Labs", Title = "Labs", HeaderTitle = "DIAGNOSTIC LABS", IsActive = false, IsCloseable = true });
        OpenTabs.Add(new MainTabItem { Id = "MessageCenter", Title = "Messages", HeaderTitle = "MESSAGE CENTER", IsActive = false, IsCloseable = true });
    }

    [RelayCommand]
    public void SelectTab(string tabId)
    {
        foreach (var tab in OpenTabs)
        {
            tab.IsActive = (tab.Id == tabId);
        }
        ActiveViewKey = tabId;
    }

    [RelayCommand]
    public void OpenTab(string tabId)
    {
        var existing = OpenTabs.FirstOrDefault(t => t.Id == tabId);
        if (existing != null)
        {
            SelectTab(tabId);
            return;
        }

        string title = tabId switch
        {
            "PatientProfile" => "Patient Profile",
            "PatientList" => "Patient Directory",
            "FileManager" => "File Manager",
            "CarePathways" => "Care Pathways",
            "Scheduler" => "Scheduler",
            "Labs" => "Labs & Diagnostics",
            "MessageCenter" => "Message Center",
            "OngoingActivities" => "Ongoing Activities",
            "Analytics" => "Analytics",
            "GrowthChart" => "Growth Chart",
            "HistoriesChart" => "Histories Chart",
            "PhysicianHandoff" => "Physician Handoff",
            "DischargeList" => "Discharge Queue",
            "ReferralsTransfer" => "Referrals & Transfer",
            "QualityMeasures" => "Quality Measures",
            "UpToDate" => "UpToDate CDS",
            "DeveloperPanel" => "Developer Panel",
            "Notifications" => "Notifications",
            "Customised" => "Custom View",
            "PatientDashboard" => "Patient Dashboard",
            _ => tabId
        };

        var newTab = new MainTabItem
        {
            Id = tabId,
            Title = title,
            HeaderTitle = title.ToUpperInvariant(),
            IsActive = true,
            IsCloseable = true
        };

        foreach (var tab in OpenTabs)
        {
            tab.IsActive = false;
        }

        OpenTabs.Add(newTab);
        ActiveViewKey = tabId;
    }

    [RelayCommand]
    public void CloseTab(string tabId)
    {
        var tab = OpenTabs.FirstOrDefault(t => t.Id == tabId);
        if (tab != null && tab.IsCloseable)
        {
            int index = OpenTabs.IndexOf(tab);
            OpenTabs.Remove(tab);

            if (tab.IsActive && OpenTabs.Count > 0)
            {
                int nextIndex = Math.Clamp(index, 0, OpenTabs.Count - 1);
                SelectTab(OpenTabs[nextIndex].Id);
            }
        }
    }

    [RelayCommand]
    public void ExecuteSearch(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return;

        string q = query.Trim().ToLowerInvariant();

        // Keyword router
        if (q.Contains("patient") && (q.Contains("list") || q.Contains("dir") || q.Contains("search") || q.Contains("all")))
        {
            OpenTab("PatientList");
        }
        else if (q.Contains("file") || q.Contains("doc") || q.Contains("upload") || q.Contains("record") || q.Contains("pdf") || q.Contains("dicom"))
        {
            OpenTab("FileManager");
        }
        else if (q.Contains("lab") || q.Contains("test") || q.Contains("blood") || q.Contains("result") || q.Contains("patholog"))
        {
            OpenTab("Labs");
        }
        else if (q.Contains("sched") || q.Contains("appoint") || q.Contains("cal") || q.Contains("slot"))
        {
            OpenTab("Scheduler");
        }
        else if (q.Contains("msg") || q.Contains("message") || q.Contains("inbox") || q.Contains("chat") || q.Contains("comm"))
        {
            OpenTab("MessageCenter");
        }
        else if (q.Contains("pathway") || q.Contains("care") || q.Contains("protocol") || q.Contains("guideline"))
        {
            OpenTab("CarePathways");
        }
        else if (q.Contains("growth") || q.Contains("pedia") || q.Contains("percentile") || q.Contains("bmi"))
        {
            OpenTab("GrowthChart");
        }
        else if (q.Contains("handoff") || q.Contains("sbar") || q.Contains("shift") || q.Contains("physician"))
        {
            OpenTab("PhysicianHandoff");
        }
        else if (q.Contains("discharge"))
        {
            OpenTab("DischargeList");
        }
        else if (q.Contains("transfer") || q.Contains("refer"))
        {
            OpenTab("ReferralsTransfer");
        }
        else if (q.Contains("analytic") || q.Contains("metric") || q.Contains("report"))
        {
            OpenTab("Analytics");
        }
        else if (q.Contains("dev") || q.Contains("config") || q.Contains("debug") || q.Contains("diag"))
        {
            OpenTab("DeveloperPanel");
        }
        else if (q.Contains("uptodate") || q.Contains("evidence") || q.Contains("drug") || q.Contains("interact"))
        {
            OpenTab("UpToDate");
        }
        else
        {
            // Default to Patient Profile / List with search term
            OpenTab("PatientList");
        }

        GlobalSearchQuery = string.Empty;
    }

    [RelayCommand]
    public void Logout()
    {
        _authService.Logout();
        LogoutRequested?.Invoke();
    }
}

