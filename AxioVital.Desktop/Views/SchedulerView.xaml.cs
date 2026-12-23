using AxioVital.Desktop.Models.Contracts;
using AxioVital.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

namespace AxioVital.Desktop.Views;

public class AppointmentRescheduleRecord : INotifyPropertyChanged
{
    public string Mrn { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public string AbhaId { get; set; } = string.Empty;
    public string DobAge { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public string CurrentApptId { get; set; } = string.Empty;
    public string CurrentDateTime { get; set; } = string.Empty;
    public string CurrentProvider { get; set; } = string.Empty;
    public string CurrentDepartment { get; set; } = string.Empty;
    public string CurrentLocation { get; set; } = string.Empty;
    public string CurrentVisitType { get; set; } = string.Empty;
    public string CurrentStatus { get; set; } = "Scheduled";

    public string RescheduleReason { get; set; } = string.Empty;
    public string RequestedOn { get; set; } = string.Empty;
    public string RequestedBy { get; set; } = string.Empty;
    public string RequestType { get; set; } = "Reschedule";
    public string Priority { get; set; } = "Normal";

    private string _status = "Pending";
    public string Status
    {
        get => _status;
        set
        {
            if (_status != value)
            {
                _status = value;
                OnPropertyChanged(nameof(Status));
                OnPropertyChanged(nameof(StatusColorBrush));
            }
        }
    }

    private string _suggestedSlotDate = string.Empty;
    public string SuggestedSlotDate
    {
        get => _suggestedSlotDate;
        set
        {
            if (_suggestedSlotDate != value)
            {
                _suggestedSlotDate = value;
                OnPropertyChanged(nameof(SuggestedSlotDate));
                OnPropertyChanged(nameof(RequestedDateTimeDisplay));
            }
        }
    }

    private string _suggestedSlotTime = string.Empty;
    public string SuggestedSlotTime
    {
        get => _suggestedSlotTime;
        set
        {
            if (_suggestedSlotTime != value)
            {
                _suggestedSlotTime = value;
                OnPropertyChanged(nameof(SuggestedSlotTime));
                OnPropertyChanged(nameof(RequestedDateTimeDisplay));
            }
        }
    }

    public string RequestedDateTimeDisplay => string.IsNullOrEmpty(SuggestedSlotDate) 
        ? SuggestedSlotTime 
        : $"{SuggestedSlotDate}, {SuggestedSlotTime}";

    public string RequestedOnByDisplay => $"{RequestedOn} by {RequestedBy}";

    public string Notes { get; set; } = string.Empty;
    public string HistoryDate1 { get; set; } = string.Empty;
    public string HistoryDate2 { get; set; } = string.Empty;

    public string ProviderDropdownSelection { get; set; } = string.Empty;
    public string VisitTypeDropdownSelection { get; set; } = string.Empty;
    public string LocationDropdownSelection { get; set; } = string.Empty;
    public string Category { get; set; } = "all_hospital";

    private SolidColorBrush _backgroundColorBrush = new(Colors.White);
    public SolidColorBrush BackgroundColorBrush
    {
        get => _backgroundColorBrush;
        set
        {
            if (_backgroundColorBrush != value)
            {
                _backgroundColorBrush = value;
                OnPropertyChanged(nameof(BackgroundColorBrush));
            }
        }
    }

    public SolidColorBrush DefaultColorBrush { get; set; } = new(Colors.White);

    public SolidColorBrush StatusColorBrush => Status switch
    {
        "Approved" => new SolidColorBrush(ColorHelper.FromArgb(255, 5, 150, 105)),
        "Declined" => new SolidColorBrush(ColorHelper.FromArgb(255, 220, 38, 38)),
        "Reviewing" => new SolidColorBrush(ColorHelper.FromArgb(255, 67, 56, 202)),
        _ => new SolidColorBrush(ColorHelper.FromArgb(255, 51, 65, 85))
    };

    public SolidColorBrush PriorityColorBrush => Priority switch
    {
        "High" => new SolidColorBrush(ColorHelper.FromArgb(255, 220, 38, 38)),
        "Low" => new SolidColorBrush(ColorHelper.FromArgb(255, 100, 116, 139)),
        _ => new SolidColorBrush(ColorHelper.FromArgb(255, 51, 65, 85))
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged(string propName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
}

public sealed partial class SchedulerView : UserControl
{

    public ObservableCollection<AppointmentRescheduleRecord> DisplayRecords { get; } = new();

    private readonly List<AppointmentRescheduleRecord> _allMasterRecords = new();
    private readonly Dictionary<string, AppointmentRescheduleRecord> _records = new();
    private AppointmentRescheduleRecord? _currentRecord;
    private string _selectedSlotTime = "04:30 PM";
    private DateTime _currentWeekStart = new DateTime(2025, 5, 26);
    private readonly List<Button> _slotButtons = new();
    private DispatcherTimer? _toastTimer;
    private readonly IAppointmentClientService? _appointmentClientService;
    private string _activeTabTag = "all_hospital";

    private static readonly SolidColorBrush EvenRowBrush = new(Colors.White);
    private static readonly SolidColorBrush OddRowBrush = new(ColorHelper.FromArgb(255, 237, 243, 248));
    private static readonly SolidColorBrush HoverRowBrush = new(ColorHelper.FromArgb(255, 208, 228, 245));

    public SchedulerView() : this(null)
    {
    }

    public SchedulerView(IAppointmentClientService? appointmentClientService)
    {
        _appointmentClientService = appointmentClientService;
        this.InitializeComponent();
        RequestsItemsControl.ItemsSource = DisplayRecords;
        InitializeRecords();
        this.Loaded += OnSchedulerViewLoaded;
        this.KeyDown += OnSchedulerViewKeyDown;
    }

    private void OnSchedulerViewLoaded(object sender, RoutedEventArgs e)
    {
        _slotButtons.Clear();
        var buttons = new[]
        {
            SlotBtn_0900, SlotBtn_0930, SlotBtn_1000, SlotBtn_1030, SlotBtn_1100, SlotBtn_1130,
            SlotBtn_0100, SlotBtn_0130, SlotBtn_0200, SlotBtn_0230, SlotBtn_0300, SlotBtn_0330, SlotBtn_0400, SlotBtn_0430,
            SlotBtn_0500, SlotBtn_0530, SlotBtn_0600, SlotBtn_0630
        };

        foreach (var btn in buttons)
        {
            if (btn != null)
            {
                _slotButtons.Add(btn);
            }
        }
    }

    private void OnSchedulerViewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Escape && RescheduleModalOverlay.Visibility == Visibility.Visible)
        {
            RescheduleModalOverlay.Visibility = Visibility.Collapsed;
            e.Handled = true;
        }
    }

    private void InitializeRecords()
    {
        _records.Clear();
        _allMasterRecords.Clear();

        // 1. Rahul Patel
        var rec1 = new AppointmentRescheduleRecord
        {
            Mrn = "1000245679",
            RequestId = "REQ-2025-001245",
            PatientName = "Rahul Patel",
            AbhaId = "1000245679",
            DobAge = "15/03/1982 (43 Y)",
            Phone = "9876500001",
            Email = "rahul.patel@email.com",
            CurrentApptId = "APT-2025-000671",
            CurrentDateTime = "28/05/2025, 10:30 AM",
            CurrentProvider = "Dr. P. Singh",
            CurrentDepartment = "Dr. P. Singh (Neurology)",
            CurrentLocation = "Neurology OPD Room 2",
            CurrentVisitType = "Routine Consultation",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Reschedule: Patient Request",
            RequestedOn = "28/05/2025, 09:15 AM",
            RequestedBy = "Rahul Patel (Patient)",
            RequestType = "Reschedule",
            Priority = "Normal",
            Status = "Pending",
            Notes = "Reschedule: Patient Request",
            HistoryDate1 = "18/05/2025, 09:00 AM",
            HistoryDate2 = "28/05/2025, 09:15 AM",
            SuggestedSlotDate = "30/05/2025",
            SuggestedSlotTime = "11:00 AM",
            ProviderDropdownSelection = "Dr. P. Singh (Neurology)",
            VisitTypeDropdownSelection = "Routine Checkup (20 min)",
            LocationDropdownSelection = "Neurology OPD Room 3",
            Category = "internal_medicine"
        };

        // 2. Maria Johnson
        var rec2 = new AppointmentRescheduleRecord
        {
            Mrn = "1000245680",
            RequestId = "REQ-2025-001246",
            PatientName = "Maria Johnson",
            AbhaId = "1000245680",
            DobAge = "12/11/1975 (49 Y)",
            Phone = "9876500002",
            Email = "maria.johnson@email.com",
            CurrentApptId = "APT-2025-000672",
            CurrentDateTime = "28/05/2025, 11:00 AM",
            CurrentProvider = "Dr. S. Reddy",
            CurrentDepartment = "Dr. S. Reddy (Cardiology)",
            CurrentLocation = "Cardiology Suite B",
            CurrentVisitType = "Follow-up Visit",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Reschedule: Work Conflict",
            RequestedOn = "28/05/2025, 09:20 AM",
            RequestedBy = "Maria Johnson (Patient)",
            RequestType = "Reschedule",
            Priority = "Normal",
            Status = "Pending",
            Notes = "Reschedule: Work Conflict",
            HistoryDate1 = "19/05/2025, 10:15 AM",
            HistoryDate2 = "28/05/2025, 09:20 AM",
            SuggestedSlotDate = "31/05/2025",
            SuggestedSlotTime = "09:30 AM",
            ProviderDropdownSelection = "Dr. S. Reddy (Cardiology)",
            VisitTypeDropdownSelection = "Follow-up Visit (15 min)",
            LocationDropdownSelection = "Cardiology Suite B",
            Category = "hospital_medicine"
        };

        // 3. David Lee
        var rec3 = new AppointmentRescheduleRecord
        {
            Mrn = "1000245681",
            RequestId = "REQ-2025-001247",
            PatientName = "David Lee",
            AbhaId = "1000245681",
            DobAge = "05/04/1990 (35 Y)",
            Phone = "9876500003",
            Email = "david.lee@email.com",
            CurrentApptId = "APT-2025-000673",
            CurrentDateTime = "28/05/2025, 03:00 PM",
            CurrentProvider = "Dr. K. Iyer",
            CurrentDepartment = "Dr. K. Iyer (Pulmonology)",
            CurrentLocation = "Pulmonary Wing 1",
            CurrentVisitType = "Specialist Review",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Reschedule: Personal Emergency",
            RequestedOn = "28/05/2025, 09:35 AM",
            RequestedBy = "David Lee (Patient)",
            RequestType = "Reschedule",
            Priority = "High",
            Status = "Reviewing",
            Notes = "Reschedule: Personal Emergency",
            HistoryDate1 = "20/05/2025, 02:00 PM",
            HistoryDate2 = "28/05/2025, 09:35 AM",
            SuggestedSlotDate = "29/05/2025",
            SuggestedSlotTime = "04:00 PM",
            ProviderDropdownSelection = "Dr. K. Iyer (Pulmonology)",
            VisitTypeDropdownSelection = "Urgent Review (15 min)",
            LocationDropdownSelection = "Pulmonary Wing 1",
            Category = "dr_sanders"
        };

        // 4. Lucia Garcia
        var rec4 = new AppointmentRescheduleRecord
        {
            Mrn = "1000245682",
            RequestId = "REQ-2025-001248",
            PatientName = "Lucia Garcia",
            AbhaId = "1000245682",
            DobAge = "19/08/1968 (56 Y)",
            Phone = "9876500004",
            Email = "lucia.garcia@email.com",
            CurrentApptId = "APT-2025-000674",
            CurrentDateTime = "29/05/2025, 09:00 AM",
            CurrentProvider = "Dr. M. Desai",
            CurrentDepartment = "Dr. M. Desai (Oncology)",
            CurrentLocation = "Oncology Clinic 4",
            CurrentVisitType = "Chemo Follow-up",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Reschedule: Travel",
            RequestedOn = "28/05/2025, 10:05 AM",
            RequestedBy = "Lucia Garcia (Patient)",
            RequestType = "Reschedule",
            Priority = "Normal",
            Status = "Approved",
            Notes = "Reschedule: Travel",
            HistoryDate1 = "15/05/2025, 08:30 AM",
            HistoryDate2 = "28/05/2025, 10:05 AM",
            SuggestedSlotDate = "29/05/2025",
            SuggestedSlotTime = "01:00 PM",
            ProviderDropdownSelection = "Dr. M. Desai (Oncology)",
            VisitTypeDropdownSelection = "Follow-up Visit (15 min)",
            LocationDropdownSelection = "Oncology Clinic 4",
            Category = "infectious_disease"
        };

        // 5. Michael Thomas
        var rec5 = new AppointmentRescheduleRecord
        {
            Mrn = "1000245683",
            RequestId = "REQ-2025-001249",
            PatientName = "Michael Thomas",
            AbhaId = "1000245683",
            DobAge = "14/02/1988 (37 Y)",
            Phone = "9876500005",
            Email = "michael.thomas@email.com",
            CurrentApptId = "APT-2025-000675",
            CurrentDateTime = "29/05/2025, 11:30 AM",
            CurrentProvider = "Dr. N. Verma",
            CurrentDepartment = "Dr. N. Verma (Dermatology)",
            CurrentLocation = "Dermatology Room 2",
            CurrentVisitType = "Procedure Review",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Reschedule: Schedule Conflict",
            RequestedOn = "28/05/2025, 10:12 AM",
            RequestedBy = "Michael Thomas (Patient)",
            RequestType = "Reschedule",
            Priority = "Normal",
            Status = "Declined",
            Notes = "Reschedule: Schedule Conflict",
            HistoryDate1 = "21/05/2025, 11:00 AM",
            HistoryDate2 = "28/05/2025, 10:12 AM",
            SuggestedSlotDate = "30/05/2025",
            SuggestedSlotTime = "10:00 AM",
            ProviderDropdownSelection = "Dr. N. Verma (Dermatology)",
            VisitTypeDropdownSelection = "Procedure Review (15 min)",
            LocationDropdownSelection = "Dermatology Room 2",
            Category = "internal_medicine"
        };

        // 6. James Kim
        var rec6 = new AppointmentRescheduleRecord
        {
            Mrn = "1000245684",
            RequestId = "REQ-2025-001250",
            PatientName = "James Kim",
            AbhaId = "1000245684",
            DobAge = "29/09/1993 (31 Y)",
            Phone = "9876500006",
            Email = "james.kim@email.com",
            CurrentApptId = "APT-2025-000676",
            CurrentDateTime = "30/05/2025, 02:00 PM",
            CurrentProvider = "Dr. P. Nair",
            CurrentDepartment = "Dr. P. Nair (Diabetology)",
            CurrentLocation = "Endocrine Suite 1",
            CurrentVisitType = "Annual Checkup",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Reschedule: Not Available",
            RequestedOn = "28/05/2025, 10:25 AM",
            RequestedBy = "James Kim (Patient)",
            RequestType = "Reschedule",
            Priority = "Low",
            Status = "Pending",
            Notes = "Reschedule: Not Available",
            HistoryDate1 = "22/05/2025, 01:45 PM",
            HistoryDate2 = "28/05/2025, 10:25 AM",
            SuggestedSlotDate = "02/06/2025",
            SuggestedSlotTime = "11:00 AM",
            ProviderDropdownSelection = "Dr. P. Nair (Diabetology)",
            VisitTypeDropdownSelection = "New Consultation (30 min)",
            LocationDropdownSelection = "Endocrine Suite 1",
            Category = "hospital_medicine"
        };

        // 7. Elizabeth Brown
        var rec7 = new AppointmentRescheduleRecord
        {
            Mrn = "1000245685",
            RequestId = "REQ-2025-001251",
            PatientName = "Elizabeth Brown",
            AbhaId = "1000245685",
            DobAge = "22/07/1986 (38 Y)",
            Phone = "9876543211",
            Email = "elizabeth.brown@email.com",
            CurrentApptId = "APT-2025-000678",
            CurrentDateTime = "30/05/2025, 04:00 PM",
            CurrentProvider = "Dr. R. Menon",
            CurrentDepartment = "Dr. R. Menon (Nephrology)",
            CurrentLocation = "NEU-02 / Bed 05",
            CurrentVisitType = "Follow-up Visit",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Reschedule: Family Function",
            RequestedOn = "28/05/2025, 10:45 AM",
            RequestedBy = "Elizabeth Brown (Patient)",
            RequestType = "Reschedule",
            Priority = "Normal",
            Status = "Pending",
            Notes = "Reschedule: Family Function",
            HistoryDate1 = "20/05/2025, 11:20 AM",
            HistoryDate2 = "28/05/2025, 10:45 AM",
            SuggestedSlotDate = "31/05/2025",
            SuggestedSlotTime = "04:30 PM",
            ProviderDropdownSelection = "Dr. R. Menon (Nephrology)",
            VisitTypeDropdownSelection = "Follow-up Visit (15 min)",
            LocationDropdownSelection = "Neurology OPD Room 3",
            Category = "dr_sanders"
        };

        // 8. Charles White
        var rec8 = new AppointmentRescheduleRecord
        {
            Mrn = "1000245686",
            RequestId = "REQ-2025-001252",
            PatientName = "Charles White",
            AbhaId = "1000245686",
            DobAge = "10/01/1979 (46 Y)",
            Phone = "9876500008",
            Email = "charles.white@email.com",
            CurrentApptId = "APT-2025-000679",
            CurrentDateTime = "31/05/2025, 10:00 AM",
            CurrentProvider = "Dr. S. Malhotra",
            CurrentDepartment = "Dr. S. Malhotra (ENT)",
            CurrentLocation = "ENT Clinic 3",
            CurrentVisitType = "Follow-up Visit",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Reschedule: Patient Request",
            RequestedOn = "28/05/2025, 11:00 AM",
            RequestedBy = "Charles White (Patient)",
            RequestType = "Reschedule",
            Priority = "Normal",
            Status = "Pending",
            Notes = "Reschedule: Patient Request",
            HistoryDate1 = "23/05/2025, 09:30 AM",
            HistoryDate2 = "28/05/2025, 11:00 AM",
            SuggestedSlotDate = "02/06/2025",
            SuggestedSlotTime = "09:00 AM",
            ProviderDropdownSelection = "Dr. S. Malhotra (ENT)",
            VisitTypeDropdownSelection = "Follow-up Visit (15 min)",
            LocationDropdownSelection = "ENT Clinic 3",
            Category = "infectious_disease"
        };

        var all = new[] { rec1, rec2, rec3, rec4, rec5, rec6, rec7, rec8 };
        foreach (var r in all)
        {
            _records[r.Mrn] = r;
            _allMasterRecords.Add(r);
        }

        ApplyCategoryFilter();
    }

    private void ApplyCategoryFilter()
    {
        DisplayRecords.Clear();

        IEnumerable<AppointmentRescheduleRecord> filtered;
        if (_activeTabTag == "all_hospital")
        {
            filtered = _allMasterRecords;
        }
        else
        {
            filtered = _allMasterRecords.Where(r => r.Category == _activeTabTag || r.Category == "all_hospital");
        }

        int index = 0;
        foreach (var item in filtered)
        {
            var brush = (index % 2 == 0) ? EvenRowBrush : OddRowBrush;
            item.DefaultColorBrush = brush;
            item.BackgroundColorBrush = brush;
            DisplayRecords.Add(item);
            index++;
        }

        if (TotalRequestsText != null)
        {
            TotalRequestsText.Text = $"All Requests: {DisplayRecords.Count}";
        }
    }

    private void OnTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Border clickedTab || clickedTab.Tag is not string tag) return;

        _activeTabTag = tag;

        // Reset all tab styles
        ResetTabStyle(TabStDominicHospital, TabStDominicHospitalText, false, "#E8EEF5", "#CBD5E1", "#334155");
        ResetTabStyle(TabInfectiousDisease, TabInfectiousDiseaseText, false, "#D5E4F2", "#A5B8CC", "#1E3A8A");
        ResetTabStyle(TabHospitalMedicine, TabHospitalMedicineText, false, "#E8EEF5", "#CBD5E1", "#334155");
        ResetTabStyle(TabInternalMedicine, TabInternalMedicineText, false, "#E8EEF5", "#CBD5E1", "#334155");
        ResetTabStyle(TabDrSanders, TabDrSandersText, false, "#E8EEF5", "#CBD5E1", "#334155");

        // Activate clicked tab
        clickedTab.Background = new SolidColorBrush(Colors.White);
        clickedTab.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 148, 163, 184));
        clickedTab.BorderThickness = new Thickness(1, 1, 1, 0);

        if (clickedTab.Child is TextBlock tb)
        {
            tb.FontWeight = FontWeights.Bold;
            tb.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 17, 24, 39));
        }

        // Update Subheader Breadcrumb text matching Image 1
        if (CurrentListTitleText != null)
        {
            CurrentListTitleText.Text = tag switch
            {
                "infectious_disease" => "St. Dominic Infectious Disease - St Dominic Hospital",
                "hospital_medicine" => "St. Dominic Hospital Medicine - St Dominic Hospital",
                "internal_medicine" => "Internal Medicine Group - St Dominic Hospital",
                "dr_sanders" => "Dr. Sanders Custom List - St Dominic Hospital",
                _ => "All Appointment Requests - St Dominic Hospital"
            };
        }

        ApplyCategoryFilter();
    }

    private static void ResetTabStyle(Border? border, TextBlock? textBlock, bool isActive, string bgHex, string borderHex, string fgHex)
    {
        if (border == null || textBlock == null) return;
        border.Background = new SolidColorBrush(ParseColor(bgHex));
        border.BorderBrush = new SolidColorBrush(ParseColor(borderHex));
        border.BorderThickness = new Thickness(1, 1, 1, 1);
        textBlock.FontWeight = isActive ? FontWeights.Bold : FontWeights.Normal;
        textBlock.Foreground = new SolidColorBrush(ParseColor(fgHex));
    }

    private static Windows.UI.Color ParseColor(string hex)
    {
        hex = hex.Replace("#", "");
        byte a = 255;
        int pos = 0;
        if (hex.Length == 8)
        {
            a = Convert.ToByte(hex.Substring(pos, 2), 16);
            pos += 2;
        }
        byte r = Convert.ToByte(hex.Substring(pos, 2), 16);
        byte g = Convert.ToByte(hex.Substring(pos + 2, 2), 16);
        byte b = Convert.ToByte(hex.Substring(pos + 4, 2), 16);
        return ColorHelper.FromArgb(a, r, g, b);
    }

    private void OnRowPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is AppointmentRescheduleRecord item)
        {
            item.BackgroundColorBrush = HoverRowBrush;
        }
    }

    private void OnRowPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is AppointmentRescheduleRecord item)
        {
            item.BackgroundColorBrush = item.DefaultColorBrush;
        }
    }

    private void OnRowPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is AppointmentRescheduleRecord item)
        {
            OpenRescheduleModalForPatient(item.Mrn);
        }
    }

    public void OpenRescheduleModalForPatient(string mrn)
    {
        if (!_records.TryGetValue(mrn, out var record))
        {
            return;
        }

        _currentRecord = record;

        // Title
        ModalWindowTitleText.Text = $"Reschedule Appointment: {record.PatientName}";

        // Card 1: Demographics
        ModalPatientNameText.Text = record.PatientName;
        ModalAbhaIdText.Text = record.AbhaId;
        ModalDobAgeText.Text = record.DobAge;
        ModalPhoneText.Text = record.Phone;
        ModalEmailText.Text = record.Email;

        // Card 2: Current Appointment
        ModalCurrentApptIdText.Text = record.CurrentApptId;
        ModalCurrentDateTimeText.Text = record.CurrentDateTime;
        ModalCurrentProviderText.Text = record.CurrentProvider;
        ModalCurrentDepartmentText.Text = record.CurrentDepartment;
        ModalCurrentLocationText.Text = record.CurrentLocation;
        ModalCurrentVisitTypeText.Text = record.CurrentVisitType;

        // Card 3: Reschedule Reason
        SetComboBoxByContent(ModalReasonComboBox, record.RescheduleReason.Replace("Reschedule: ", ""));

        // Middle Card: Select New Appointment Slot
        SetComboBoxByContent(ModalSlotProviderComboBox, record.ProviderDropdownSelection);
        SetComboBoxByContent(ModalSlotVisitTypeComboBox, record.VisitTypeDropdownSelection);
        SetComboBoxByContent(ModalSlotLocationComboBox, record.LocationDropdownSelection);

        // Date range
        _currentWeekStart = new DateTime(2025, 5, 26);
        UpdateDateRangeText();

        // Highlight requested slot
        HighlightSlot(record.SuggestedSlotTime);

        // Right Card 1: Request Details
        ModalRequestIdText.Text = record.RequestId;
        ModalRequestedOnText.Text = record.RequestedOn;
        ModalRequestedByText.Text = record.RequestedBy;
        ModalRequestTypeText.Text = record.RequestType;

        // Priority Badge
        UpdatePriorityBadge(record.Priority);

        // Status Badge
        UpdateStatusBadge(record.Status);

        ModalNotesText.Text = record.Notes;

        // Right Card 2: History
        ModalHistoryDate1Text.Text = record.HistoryDate1;
        ModalHistoryDate2Text.Text = record.HistoryDate2;

        // Open Modal
        RescheduleModalOverlay.Visibility = Visibility.Visible;
    }

    private void UpdatePriorityBadge(string priority)
    {
        ModalPriorityBadgeText.Text = priority;
        if (string.Equals(priority, "High", StringComparison.OrdinalIgnoreCase))
        {
            ModalPriorityBadgeBorder.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 254, 226, 226));
            ModalPriorityBadgeText.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 220, 38, 38));
        }
        else if (string.Equals(priority, "Low", StringComparison.OrdinalIgnoreCase))
        {
            ModalPriorityBadgeBorder.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 243, 244, 246));
            ModalPriorityBadgeText.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 75, 85, 99));
        }
        else
        {
            ModalPriorityBadgeBorder.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 225, 240, 250));
            ModalPriorityBadgeText.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 0, 102, 204));
        }
    }

    private void UpdateStatusBadge(string status)
    {
        ModalStatusBadgeText.Text = status;
        if (string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase))
        {
            ModalStatusBadgeBorder.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 209, 250, 229));
            ModalStatusBadgeText.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 5, 150, 105));
        }
        else if (string.Equals(status, "Declined", StringComparison.OrdinalIgnoreCase))
        {
            ModalStatusBadgeBorder.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 254, 226, 226));
            ModalStatusBadgeText.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 220, 38, 38));
        }
        else if (string.Equals(status, "Reviewing", StringComparison.OrdinalIgnoreCase))
        {
            ModalStatusBadgeBorder.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 224, 231, 255));
            ModalStatusBadgeText.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 67, 56, 202));
        }
        else
        {
            ModalStatusBadgeBorder.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 254, 243, 199));
            ModalStatusBadgeText.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 217, 119, 6));
        }
    }

    private static void SetComboBoxByContent(ComboBox combo, string text)
    {
        if (combo == null || string.IsNullOrWhiteSpace(text)) return;
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is ComboBoxItem cbi && (cbi.Content?.ToString()?.Trim() == text.Trim() || text.Trim().Contains(cbi.Content?.ToString()?.Trim() ?? "---")))
            {
                combo.SelectedIndex = i;
                return;
            }
        }
        combo.SelectedIndex = 0;
    }

    private void OnSlotButtonClicked(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string time)
        {
            HighlightSlot(time);
        }
    }

    private void HighlightSlot(string slotTime)
    {
        _selectedSlotTime = slotTime;
        foreach (var btn in _slotButtons)
        {
            string? tag = btn.Tag?.ToString();
            if (string.Equals(tag, slotTime, StringComparison.OrdinalIgnoreCase))
            {
                btn.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 12, 74, 115));
                btn.Foreground = new SolidColorBrush(Colors.White);
                btn.FontWeight = FontWeights.Bold;
                btn.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 12, 74, 115));
            }
            else
            {
                btn.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 248, 250, 252));
                btn.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 30, 41, 59));
                btn.FontWeight = FontWeights.Normal;
                btn.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 203, 213, 225));
            }
        }

        if (_currentRecord != null)
        {
            ModalSelectedSlotText.Text = $"Selected: {_currentRecord.SuggestedSlotDate} at {_selectedSlotTime} with {_currentRecord.CurrentProvider}";
        }
    }

    private void OnPrevWeekClicked(object sender, RoutedEventArgs e)
    {
        _currentWeekStart = _currentWeekStart.AddDays(-7);
        UpdateDateRangeText();
    }

    private void OnNextWeekClicked(object sender, RoutedEventArgs e)
    {
        _currentWeekStart = _currentWeekStart.AddDays(7);
        UpdateDateRangeText();
    }

    private void UpdateDateRangeText()
    {
        DateTime weekEnd = _currentWeekStart.AddDays(6);
        ModalDateRangeText.Text = $"{_currentWeekStart:dd/MM/yyyy} – {weekEnd:dd/MM/yyyy} (UTC)";
    }

    private void OnCloseModalClicked(object sender, RoutedEventArgs e)
    {
        RescheduleModalOverlay.Visibility = Visibility.Collapsed;
    }

    private void OnModalBackdropPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, RescheduleModalOverlay))
        {
            RescheduleModalOverlay.Visibility = Visibility.Collapsed;
            e.Handled = true;
        }
    }

    private void OnModalDialogContentPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private async void OnConfirmRescheduleClicked(object sender, RoutedEventArgs e)
    {
        if (_currentRecord == null)
        {
            RescheduleModalOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        var apptService = _appointmentClientService ?? App.Services?.GetService<IAppointmentClientService>();
        if (apptService != null)
        {
            try
            {
                DateTime proposedStart = DateTime.UtcNow.AddDays(1);
                if (DateTime.TryParse($"{_currentRecord.SuggestedSlotDate} {_selectedSlotTime}", out var parsedDt))
                {
                    proposedStart = DateTime.SpecifyKind(parsedDt, DateTimeKind.Utc);
                }

                Guid apptId = Guid.Empty;
                if (!Guid.TryParse(_currentRecord.CurrentApptId, out apptId))
                {
                    apptId = Guid.NewGuid();
                }

                var req = new RescheduleAppointmentRequest
                {
                    NewStartUtc = proposedStart,
                    NewEndUtc = proposedStart.AddMinutes(30),
                    NewProviderName = _currentRecord.CurrentProvider,
                    NewLocation = _currentRecord.CurrentLocation,
                    Reason = _currentRecord.RescheduleReason ?? "Patient requested reschedule."
                };

                var result = await apptService.RescheduleAppointmentAsync(apptId, req);
                if (!result.IsSuccess && result.StatusCode != 404 && result.StatusCode != 0)
                {
                    ShowToastNotification($"Notice: {result.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                ShowToastNotification($"Reschedule offline: {ex.Message}");
            }
        }

        _currentRecord.Status = "Approved";
        _currentRecord.SuggestedSlotTime = _selectedSlotTime;

        // Feedback notification
        ShowToastNotification($"Appointment for {_currentRecord.PatientName} successfully rescheduled to {_currentRecord.SuggestedSlotDate}, {_selectedSlotTime}.");

        RescheduleModalOverlay.Visibility = Visibility.Collapsed;
    }

    private void OnCancelRequestClicked(object sender, RoutedEventArgs e)
    {
        if (_currentRecord != null)
        {
            _currentRecord.Status = "Declined";
            ShowToastNotification($"Reschedule request for {_currentRecord.PatientName} has been cancelled.");
        }

        RescheduleModalOverlay.Visibility = Visibility.Collapsed;
    }

    private void OnViewAllHistoryClicked(object sender, RoutedEventArgs e)
    {
        if (_currentRecord != null)
        {
            ShowToastNotification($"Displaying complete audit history for Request {_currentRecord.RequestId}.");
        }
    }

    private void OnRefreshListClicked(object sender, RoutedEventArgs e)
    {
        InitializeRecords();
        ShowToastNotification("Appointment reschedule requests refreshed.");
    }

    private void ShowToastNotification(string message)
    {
        ToastMessageText.Text = message;
        RescheduleToastNotification.Visibility = Visibility.Visible;

        _toastTimer?.Stop();
        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _toastTimer.Tick += (s, e) =>
        {
            _toastTimer.Stop();
            RescheduleToastNotification.Visibility = Visibility.Collapsed;
        };
        _toastTimer.Start();
    }

    private void OnDismissToastClicked(object sender, RoutedEventArgs e)
    {
        _toastTimer?.Stop();
        RescheduleToastNotification.Visibility = Visibility.Collapsed;
    }
}
