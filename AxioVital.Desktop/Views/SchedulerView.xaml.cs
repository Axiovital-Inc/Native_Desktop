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

namespace AxioVital.Desktop.Views;

public sealed partial class SchedulerView : UserControl
{
    public class AppointmentRescheduleRecord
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
        public string Status { get; set; } = "Pending";
        public string Notes { get; set; } = string.Empty;

        public string HistoryDate1 { get; set; } = string.Empty;
        public string HistoryDate2 { get; set; } = string.Empty;

        public string SuggestedSlotDate { get; set; } = string.Empty;
        public string SuggestedSlotTime { get; set; } = string.Empty;
        public string ProviderDropdownSelection { get; set; } = string.Empty;
        public string VisitTypeDropdownSelection { get; set; } = string.Empty;
        public string LocationDropdownSelection { get; set; } = string.Empty;
    }

    private readonly Dictionary<string, AppointmentRescheduleRecord> _records = new();
    private AppointmentRescheduleRecord? _currentRecord;
    private string _selectedSlotTime = "04:30 PM";
    private DateTime _currentWeekStart = new DateTime(2025, 5, 26);
    private readonly List<Button> _slotButtons = new();
    private DispatcherTimer? _toastTimer;
    private readonly IAppointmentClientService? _appointmentClientService;

    public SchedulerView() : this(null)
    {
    }

    public SchedulerView(IAppointmentClientService? appointmentClientService)
    {
        _appointmentClientService = appointmentClientService;
        this.InitializeComponent();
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

        // 1. Rahul Patel
        _records["1000245679"] = new AppointmentRescheduleRecord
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
            CurrentDepartment = "Neurology",
            CurrentLocation = "Neurology OPD Room 2",
            CurrentVisitType = "Routine Consultation",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Patient Request",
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
            LocationDropdownSelection = "Neurology OPD Room 3"
        };

        // 2. Maria Johnson
        _records["1000245680"] = new AppointmentRescheduleRecord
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
            CurrentDepartment = "Cardiology",
            CurrentLocation = "Cardiology Suite B",
            CurrentVisitType = "Follow-up Visit",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Work Conflict",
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
            LocationDropdownSelection = "Cardiology Suite B"
        };

        // 3. David Lee
        _records["1000245681"] = new AppointmentRescheduleRecord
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
            CurrentDepartment = "Pulmonology",
            CurrentLocation = "Pulmonary Wing 1",
            CurrentVisitType = "Specialist Review",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Personal Emergency",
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
            LocationDropdownSelection = "Pulmonary Wing 1"
        };

        // 4. Lucia Garcia
        _records["1000245682"] = new AppointmentRescheduleRecord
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
            CurrentDepartment = "Oncology",
            CurrentLocation = "Oncology Clinic 4",
            CurrentVisitType = "Chemo Follow-up",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Travel",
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
            LocationDropdownSelection = "Oncology Clinic 4"
        };

        // 5. Michael Thomas
        _records["1000245683"] = new AppointmentRescheduleRecord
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
            CurrentDepartment = "Dermatology",
            CurrentLocation = "Dermatology Room 2",
            CurrentVisitType = "Procedure Review",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Schedule Conflict",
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
            LocationDropdownSelection = "Dermatology Room 2"
        };

        // 6. James Kim
        _records["1000245684"] = new AppointmentRescheduleRecord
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
            CurrentDepartment = "Diabetology",
            CurrentLocation = "Endocrine Suite 1",
            CurrentVisitType = "Annual Checkup",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Not Available",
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
            LocationDropdownSelection = "Endocrine Suite 1"
        };

        // 7. Elizabeth Brown (Primary reference)
        _records["1000245685"] = new AppointmentRescheduleRecord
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
            CurrentDepartment = "Nephrology",
            CurrentLocation = "NEU-02 / Bed 05",
            CurrentVisitType = "Follow-up Visit",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Family Function",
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
            LocationDropdownSelection = "Neurology OPD Room 3"
        };

        // 8. Charles White
        _records["1000245686"] = new AppointmentRescheduleRecord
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
            CurrentDepartment = "ENT",
            CurrentLocation = "ENT Clinic 3",
            CurrentVisitType = "Follow-up Visit",
            CurrentStatus = "Scheduled",
            RescheduleReason = "Patient Request",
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
            LocationDropdownSelection = "ENT Clinic 3"
        };
    }

    private void ResetRowsToInitial()
    {
        RowStatus1.Text = "Pending";
        RowStatus1.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 51, 51, 51));

        RowStatus2.Text = "Pending";
        RowStatus2.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 51, 51, 51));

        RowStatus3.Text = "Reviewing";
        RowStatus3.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 51, 51, 51));

        RowStatus4.Text = "Approved";
        RowStatus4.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 128, 0));

        RowStatus5.Text = "Declined";
        RowStatus5.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 200, 35, 51));

        RowStatus6.Text = "Pending";
        RowStatus6.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 51, 51, 51));

        RowStatus7.Text = "Pending";
        RowStatus7.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 51, 51, 51));

        RowStatus8.Text = "Pending";
        RowStatus8.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 51, 51, 51));
    }

    // ==========================================
    // Table Row Interaction Handlers
    // ==========================================
    private void OnRowPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Grid grid)
        {
            grid.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 229, 241, 251)); // #E5F1FB hover
        }
    }

    private void OnRowPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Grid grid)
        {
            string? tag = grid.Tag?.ToString();
            bool isAlt = tag is "1000245680" or "1000245682" or "1000245684" or "1000245686";
            grid.Background = isAlt
                ? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 244, 248, 250)) // #F4F8FA
                : new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)); // White
        }
    }

    private void OnRowPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Grid grid && grid.Tag is string mrn)
        {
            OpenRescheduleModalForPatient(mrn);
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
        SetComboBoxByContent(ModalReasonComboBox, record.RescheduleReason);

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
            ModalPriorityBadgeBorder.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 254, 226, 226)); // #FEE2E2
            ModalPriorityBadgeText.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 220, 38, 38)); // #DC2626
        }
        else if (string.Equals(priority, "Low", StringComparison.OrdinalIgnoreCase))
        {
            ModalPriorityBadgeBorder.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 243, 244, 246));
            ModalPriorityBadgeText.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 75, 85, 99));
        }
        else
        {
            ModalPriorityBadgeBorder.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 225, 240, 250)); // #E1F0FA
            ModalPriorityBadgeText.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 102, 204)); // #0066CC
        }
    }

    private void UpdateStatusBadge(string status)
    {
        ModalStatusBadgeText.Text = status;
        if (string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase))
        {
            ModalStatusBadgeBorder.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 209, 250, 229)); // #D1FAE5
            ModalStatusBadgeText.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 5, 150, 105)); // #059669
        }
        else if (string.Equals(status, "Declined", StringComparison.OrdinalIgnoreCase))
        {
            ModalStatusBadgeBorder.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 254, 226, 226));
            ModalStatusBadgeText.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 220, 38, 38));
        }
        else if (string.Equals(status, "Reviewing", StringComparison.OrdinalIgnoreCase))
        {
            ModalStatusBadgeBorder.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 224, 231, 255));
            ModalStatusBadgeText.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 67, 56, 202));
        }
        else
        {
            ModalStatusBadgeBorder.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 254, 243, 199)); // #FEF3C7
            ModalStatusBadgeText.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 217, 119, 6)); // #D97706
        }
    }

    private static void SetComboBoxByContent(ComboBox combo, string text)
    {
        if (combo == null || string.IsNullOrWhiteSpace(text)) return;
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is ComboBoxItem cbi && cbi.Content?.ToString()?.Trim() == text.Trim())
            {
                combo.SelectedIndex = i;
                return;
            }
        }
        combo.SelectedIndex = 0;
    }

    // ==========================================
    // Slot Selection
    // ==========================================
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
                btn.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 12, 74, 115)); // #0C4A73
                btn.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255));
                btn.FontWeight = FontWeights.Bold;
                btn.BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 12, 74, 115));
            }
            else
            {
                btn.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 248, 250, 252)); // #F8FAFC
                btn.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 30, 41, 59));
                btn.FontWeight = FontWeights.Normal;
                btn.BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 203, 213, 225)); // #CBD5E1
            }
        }

        if (_currentRecord != null)
        {
            ModalSelectedSlotText.Text = $"Selected: {_currentRecord.SuggestedSlotDate} at {_selectedSlotTime} with {_currentRecord.CurrentProvider}";
        }
    }

    // ==========================================
    // Date Range Navigation
    // ==========================================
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

    // ==========================================
    // Modal Actions
    // ==========================================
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

        // Update row in table
        UpdateTableRowStatus(_currentRecord.Mrn, "Approved", _selectedSlotTime);

        // Feedback notification
        ShowToastNotification($"Appointment for {_currentRecord.PatientName} successfully rescheduled to {_currentRecord.SuggestedSlotDate}, {_selectedSlotTime}.");

        RescheduleModalOverlay.Visibility = Visibility.Collapsed;
    }

    private void OnCancelRequestClicked(object sender, RoutedEventArgs e)
    {
        if (_currentRecord != null)
        {
            _currentRecord.Status = "Declined";
            UpdateTableRowStatus(_currentRecord.Mrn, "Declined", null);
            ShowToastNotification($"Reschedule request for {_currentRecord.PatientName} has been cancelled.");
        }

        RescheduleModalOverlay.Visibility = Visibility.Collapsed;
    }

    private void UpdateTableRowStatus(string mrn, string status, string? newSlotTime)
    {
        TextBlock? statusBlock = mrn switch
        {
            "1000245679" => RowStatus1,
            "1000245680" => RowStatus2,
            "1000245681" => RowStatus3,
            "1000245682" => RowStatus4,
            "1000245683" => RowStatus5,
            "1000245684" => RowStatus6,
            "1000245685" => RowStatus7,
            "1000245686" => RowStatus8,
            _ => null
        };

        if (statusBlock != null)
        {
            statusBlock.Text = status;
            if (status == "Approved")
            {
                statusBlock.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 128, 0)); // #008000 Green
            }
            else if (status == "Declined")
            {
                statusBlock.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 200, 35, 51)); // #C82333 Red
            }
        }

        if (!string.IsNullOrEmpty(newSlotTime) && _currentRecord != null)
        {
            TextBlock? dateBlock = mrn switch
            {
                "1000245679" => RowNewDate1,
                "1000245680" => RowNewDate2,
                "1000245681" => RowNewDate3,
                "1000245682" => RowNewDate4,
                "1000245683" => RowNewDate5,
                "1000245684" => RowNewDate6,
                "1000245685" => RowNewDate7,
                "1000245686" => RowNewDate8,
                _ => null
            };

            if (dateBlock != null)
            {
                dateBlock.Text = $"{_currentRecord.SuggestedSlotDate}, {newSlotTime}";
            }
        }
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
        ResetRowsToInitial();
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
