using AxioVital.Desktop.Models.Contracts;
using AxioVital.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Windows.Foundation;

namespace AxioVital.Desktop.Views;

/// <summary>
/// 1:1 Replica of AxioVital Imaging: Online Work List for AxioVital Care Pathways full screen mode.
/// </summary>
public sealed partial class CarePathwaysView : UserControl
{
    public event EventHandler? ExitRequested;
    public event EventHandler<PatientSelectedEventArgs>? PatientSelected;
    public event EventHandler<PatientOperationEventArgs>? PatientOperationRequested;

    private readonly List<WorkListItem> _allCases = new();
    private readonly ObservableCollection<WorkListItem> _displayedCases = new();
    private readonly ObservableCollection<WorkListItem> _pinnedPatients = new();
    private bool _isSortAscending = true;
    private WorkListItem? _contextSelectedCase;
    private string _activeOperation = "Appointments";
    private DateTime _lastMenuOpenTime = DateTime.MinValue;
    private Action? _currentUndoAction;
    private DispatcherTimer? _toastTimer;
    private readonly ICarePathwayClientService? _carePathwayService;

    public CarePathwaysView() : this(null)
    {
    }

    public CarePathwaysView(ICarePathwayClientService? carePathwayService)
    {
        _carePathwayService = carePathwayService;
        this.InitializeComponent();
        this.IsTabStop = true;
        InitializeWorkListData();
        ApplyFilter();
        this.Loaded += (s, e) =>
        {
            this.Focus(FocusState.Programmatic);
            _ = LoadBackendCasesAsync();
        };
        this.KeyDown += OnCarePathwaysKeyDown;
    }

    private void OnCarePathwaysKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Escape)
        {
            if (ClinicalOperationModalOverlay != null && ClinicalOperationModalOverlay.Visibility == Visibility.Visible)
            {
                ClinicalOperationModalOverlay.Visibility = Visibility.Collapsed;
                e.Handled = true;
                return;
            }

            if (CaseDetailsModalOverlay != null && CaseDetailsModalOverlay.Visibility == Visibility.Visible)
            {
                CaseDetailsModalOverlay.Visibility = Visibility.Collapsed;
                e.Handled = true;
                return;
            }

            ExitRequested?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
    }

    private void InitializeWorkListData()
    {
        _allCases.Clear();

        // Exact cases matching screenshot
        var rawData = new[]
        {
            ("SNIRNSURG15, Ella", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000064", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600015", "003600015"),
            ("SNIRNSURG15, Ella", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000063", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600015", "003600015"),
            ("SNIRNSURG14, Chloe", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000062", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600014", "003600014"),
            ("SNIRNSURG14, Chloe", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000061", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600014", "003600014"),
            ("SNIRNSURG13, Sofia", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000060", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600013", "003600013"),
            ("SNIRNSURG13, Sofia", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000059", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600013", "003600013"),
            ("SNIRNSURG12, Avery", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000058", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600012", "003600012"),
            ("SNIRNSURG12, Avery", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000057", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600012", "003600012"),
            ("SNIRNSURG11, Charlotte", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000055", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600011", "003600011"),
            ("SNIRNSURG11, Charlotte", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000056", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600011", "003600011"),
            ("SNIRNSURG10, Elizabeth", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000054", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "VMC IntraOp ENDO", "003600010", "003600010"),
            ("SNIRNSURG10, Elizabeth", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000053", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "VMC IntraOp ENDO", "003600010", "003600010"),
            ("SNIRNSURG09, Madison", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000052", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600009", "003600009"),
            ("SNIRNSURG09, Madison", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000051", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600009", "003600009"),
            ("SNIRNSURG08, Abigail", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000050", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600008", "003600008"),
            ("SNIRNSURG08, Abigail", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000049", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600008", "003600008"),
            ("SNIRNSURG07, Emily", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000048", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600007", "003600007"),
            ("SNIRNSURG07, Emily", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000047", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600007", "003600007"),
            ("SNIRNSURG06, Mia", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000046", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600006", "003600006"),
            ("SNIRNSURG06, Mia", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000045", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600006", "003600006"),
            ("SNIRNSURG05, Ava", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000044", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600005", "003600005"),
            ("SNIRNSURG05, Ava", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000043", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600005", "003600005"),
            ("SNIRNSURG04, Isabella", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000041", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600004", "003600004"),
            ("SNIRNSURG04, Isabella", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000042", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600004", "003600004"),
            ("SNIRNSURG03, Olivia", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000039", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600003", "003600003"),
            ("SNIRNSURG03, Olivia", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000040", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600003", "003600003"),
            ("SNIRNSURG02, Emma", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000037", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600002", "003600002"),
            ("SNIRNSURG02, Emma", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000038", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600002", "003600002"),
            ("SNIRNSURG01, Sophia", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000014", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "RSDS", "003600001", "003600001"),
            ("SNIRNSURG00, PeriopTEST", true, "Inpatient", "XR Knee Complete 4+ Views", "XR-21-0000010", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "VMC OR", "003600000", "003600000"),
            ("SNIRNSURG00, PeriopTEST", true, "Inpatient", "XR Chest 2 Views", "XR-21-0000011", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "VMC OR", "003600000", "003600000"),
            ("RADTECH13, Sofia", true, "Outpatient", "MRI Knee w/o Contrast Left", "MR-21-0000014", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "V Radiology", "003400013", "003400013"),
            ("RADTECH13, Sofia", true, "Outpatient", "CT Thorax w/o Contrast", "CT-21-0000015", "Routine", "6/1/2023 1:00 AM", "4/5/2022 9:12 AM", "Replaced", "V Radiology", "003400013", "003400013"),
            ("RADTECH13, Sofia", true, "Outpatient", "XR Chest 1 View", "XR-21-0000141", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "V Radiology", "003400013", "003400013"),
            ("RADTECH13, Sofia", true, "Outpatient", "XR Foot 2 Views Right", "XR-22-0000043", "Routine", "6/1/2023 1:00 AM", "6/1/2022 10:12 AM", "Canceled", "V Radiology", "003400013", "003400013"),
            ("RADTECH13, Sofia", true, "Outpatient", "CT Thorax w/o Contrast", "CT-21-0000015", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "V Radiology", "003400013", "003400013"),
            ("RADTECH13, Sofia", true, "Outpatient", "XR Elbow 2 Views Left", "XR-21-0000142", "Routine", "6/1/2023 1:00 AM", "6/1/2023 1:00 AM", "Ordered", "V Radiology", "003400013", "003400013"),
            ("RADTECH13, Sofia", true, "Outpatient", "XR Hand 2 Views Left", "XR-21-0000143", "Routine", "6/1/2023 1:00 AM", "12/13/2021 8:37 AM", "Final", "V Radiology", "003400013", "003400013")
        };

        foreach (var item in rawData)
        {
            _allCases.Add(new WorkListItem
            {
                PatientName = item.Item1,
                HasAllergies = item.Item2,
                PatientType = item.Item3,
                ProcedureName = item.Item4,
                AccessionNumber = item.Item5,
                Priority = item.Item6,
                RequestedDateTime = item.Item7,
                StatusDateTime = item.Item8,
                Status = item.Item9,
                NurseUnit = item.Item10,
                MRN = item.Item11,
                FIN = item.Item12
            });
        }

        // Generate additional cases to achieve the exact 196 total cases shown in the screenshot
        var sampleProcedures = new[]
        {
            "XR Pelvis 1-2 Views", "CT Abdomen/Pelvis w/ Contrast", "US Abdomen Complete", "XR Spine Lumbar 2-3 Views",
            "MRI Brain w/ & w/o Contrast", "XR Shoulder Complete 2+ Views", "CT Head w/o Contrast", "US Lower Extremity Venous",
            "XR Ankle 3 Views Right", "XR Wrist 3 Views Left", "MRI Spine Lumbar w/o Contrast", "NM Bone Scan Whole Body"
        };
        var sampleUnits = new[] { "RSDS", "VMC OR", "VMC IntraOp ENDO", "V Radiology", "ICU-EAST", "3-NORTH", "ED-TRAUMA" };
        var sampleStatuses = new[] { "Ordered", "Ordered", "Ordered", "In Progress", "Replaced", "Canceled", "Final" };
        var sampleTypes = new[] { "Inpatient", "Inpatient", "Outpatient" };

        int seedCount = _allCases.Count;
        for (int i = seedCount; i < 196; i++)
        {
            int pNum = (i - seedCount) + 16;
            string pName = $"SNIRNSURG{pNum:D2}, Patient{pNum}";
            string proc = sampleProcedures[i % sampleProcedures.Length];
            string unit = sampleUnits[i % sampleUnits.Length];
            string stat = sampleStatuses[i % sampleStatuses.Length];
            string pType = sampleTypes[i % sampleTypes.Length];
            string mrn = $"00360{i:D4}";
            string acc = $"XR-21-0000{i + 50:D3}";

            _allCases.Add(new WorkListItem
            {
                PatientName = pName,
                HasAllergies = true,
                PatientType = pType,
                ProcedureName = proc,
                AccessionNumber = acc,
                Priority = (i % 8 == 0) ? "STAT" : "Routine",
                RequestedDateTime = "6/1/2023 1:00 AM",
                StatusDateTime = (stat == "Final" || stat == "Replaced") ? "5/12/2023 2:15 PM" : "6/1/2023 1:00 AM",
                Status = stat,
                NurseUnit = unit,
                MRN = mrn,
                FIN = mrn
            });
        }

        WorkListListView.ItemsSource = _displayedCases;

        // Initialize pinned patients matching screenshot (📌 SMITH, FRANK ▼ JONES, GRACE ▼)
        _pinnedPatients.Clear();
        _pinnedPatients.Add(new WorkListItem
        {
            PatientName = "SMITH, FRANK",
            MRN = "003600001",
            FIN = "003600001",
            ProcedureName = "XR Knee Complete 4+ Views",
            AccessionNumber = "XR-21-0000014",
            NurseUnit = "RSDS",
            Status = "Ordered",
            IsPinned = true
        });
        _pinnedPatients.Add(new WorkListItem
        {
            PatientName = "JONES, GRACE",
            MRN = "003600002",
            FIN = "003600002",
            ProcedureName = "XR Chest 2 Views",
            AccessionNumber = "XR-21-0000037",
            NurseUnit = "RSDS",
            Status = "Ordered",
            IsPinned = true
        });

        if (PinnedPatientsItemsControl != null)
        {
            PinnedPatientsItemsControl.ItemsSource = _pinnedPatients;
        }
    }

    private void ApplyFilter()
    {
        string selectedStatus = "All";
        if (ExamStatusComboBox?.SelectedItem is ComboBoxItem cbiStatus && cbiStatus.Content is string sText)
        {
            selectedStatus = sText;
        }

        string searchText = FilterSearchBox?.Text?.Trim() ?? string.Empty;

        var query = _allCases.AsEnumerable();

        if (!string.Equals(selectedStatus, "All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(c => string.Equals(c.Status, selectedStatus, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            query = query.Where(c =>
                c.PatientName.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                c.ProcedureName.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                c.AccessionNumber.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                c.MRN.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                c.NurseUnit.Contains(searchText, StringComparison.OrdinalIgnoreCase));
        }

        if (_isSortAscending)
        {
            query = query.OrderBy(c => c.PatientName);
        }
        else
        {
            query = query.OrderByDescending(c => c.PatientName);
        }

        _displayedCases.Clear();
        int rowIndex = 0;
        foreach (var item in query)
        {
            item.BackgroundBrush = (rowIndex % 2 == 0) ? new SolidColorBrush(Microsoft.UI.Colors.White) : new SolidColorBrush(Windows.UI.Color.FromArgb(255, 246, 250, 254));
            _displayedCases.Add(item);
            rowIndex++;
        }
    }

    private void OnExamStatusSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyFilter();
    }

    private void OnScheduleIndicatorSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyFilter();
    }

    private void OnFilterSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        if (SearchPlaceholderText != null)
        {
            SearchPlaceholderText.Visibility = string.IsNullOrEmpty(FilterSearchBox?.Text) ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;
        }
        ApplyFilter();
    }

    private void OnSortByPatientNameClicked(object sender, PointerRoutedEventArgs e)
    {
        _isSortAscending = !_isSortAscending;
        ApplyFilter();
    }

    private void OnTableScrollViewerViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
    {
        if (HeaderScrollViewer != null && TableScrollViewer != null)
        {
            HeaderScrollViewer.ChangeView(TableScrollViewer.HorizontalOffset, null, null, true);
        }
    }

    private void OnWorkListSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (WorkListListView.SelectedItem is WorkListItem selected)
        {
            _contextSelectedCase = selected;
        }
    }

    private void OnWorkListItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is WorkListItem item)
        {
            _contextSelectedCase = item;
            WorkListListView.SelectedItem = item;
        }
    }

    private void OnRowTapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is WorkListItem item)
        {
            _contextSelectedCase = item;
            WorkListListView.SelectedItem = item;
        }
    }

    private void OnPatientNameTapped(object sender, TappedRoutedEventArgs e)
    {
        if ((DateTime.Now - _lastMenuOpenTime).TotalMilliseconds < 400)
            return;

        if (sender is FrameworkElement fe && fe.DataContext is WorkListItem item)
        {
            e.Handled = true;
            OpenPatientProfile(item);
        }
    }

    private void OnWorkListDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if ((DateTime.Now - _lastMenuOpenTime).TotalMilliseconds < 400)
            return;

        var selected = WorkListListView.SelectedItem as WorkListItem ?? _displayedCases.FirstOrDefault();
        if (selected != null)
        {
            OpenPatientProfile(selected);
        }
    }

    public void OpenPatientProfile(WorkListItem item)
    {
        if (item == null) return;
        PatientContextMenu?.Hide();
        _contextSelectedCase = item;
        WorkListListView.SelectedItem = item;
        PatientSelected?.Invoke(this, new PatientSelectedEventArgs { PatientName = item.PatientName });
    }

    private void ShowSelectedCaseDetails()
    {
        var selected = WorkListListView.SelectedItem as WorkListItem ?? _displayedCases.FirstOrDefault();
        if (selected != null && CaseDetailsModalOverlay != null)
        {
            ModalPatientNameText.Text = selected.PatientName;
            ModalMrnFinText.Text = $"{selected.MRN} / {selected.FIN}";
            ModalProcedureText.Text = selected.ProcedureName;
            ModalAccessionText.Text = selected.AccessionNumber;
            ModalPatientTypeText.Text = selected.PatientType;
            ModalPriorityText.Text = selected.Priority;
            ModalStatusText.Text = selected.Status;
            ModalNurseUnitText.Text = selected.NurseUnit;
            ModalDateText.Text = $"{selected.RequestedDateTime} / {selected.StatusDateTime}";

            CaseDetailsModalOverlay.Visibility = Visibility.Visible;
        }
    }

    private void OnCloseCaseDetailsClicked(object sender, RoutedEventArgs e)
    {
        if (CaseDetailsModalOverlay != null)
        {
            CaseDetailsModalOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void OnCaseDetailsBackdropPressed(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, CaseDetailsModalOverlay))
        {
            CaseDetailsModalOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void OnCaseDetailsDialogPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private void OnRefreshClicked(object sender, RoutedEventArgs e)
    {
        if (AsOfTimestampText != null)
        {
            AsOfTimestampText.Text = $"As of: {DateTime.Now:h:mm tt}";
        }
        _ = LoadBackendCasesAsync();
        ApplyFilter();
    }

    private async Task LoadBackendCasesAsync()
    {
        var service = _carePathwayService ?? App.Services?.GetService<ICarePathwayClientService>();
        if (service == null) return;

        try
        {
            var cases = await service.GetCarePathwayCasesAsync();
            if (cases != null && cases.Count > 0)
            {
                foreach (var c in cases)
                {
                    var existing = _allCases.FirstOrDefault(x => x.AccessionNumber == c.AccessionNumber || (x.CaseId.HasValue && x.CaseId == c.Id));
                    if (existing != null)
                    {
                        existing.Status = c.Status;
                        existing.StatusDateTime = c.StatusDateTimeUtc.ToLocalTime().ToString("M/d/yyyy h:mm tt");
                    }
                    else
                    {
                        _allCases.Insert(0, new WorkListItem
                        {
                            CaseId = c.Id,
                            PatientName = c.PatientName,
                            HasAllergies = c.HasAllergies,
                            PatientType = c.PatientType,
                            ProcedureName = c.ProcedureName,
                            AccessionNumber = c.AccessionNumber,
                            Priority = c.Priority,
                            RequestedDateTime = c.RequestedDateTimeUtc.ToLocalTime().ToString("M/d/yyyy h:mm tt"),
                            StatusDateTime = c.StatusDateTimeUtc.ToLocalTime().ToString("M/d/yyyy h:mm tt"),
                            Status = c.Status,
                            NurseUnit = c.PerformingLocation,
                            MRN = c.PatientMrn,
                            FIN = c.FinancialNumber ?? string.Empty
                        });
                    }
                }
                ApplyFilter();
            }
        }
        catch
        {
            // Preserve existing offline list
        }
    }

    private void OnExitClicked(object sender, RoutedEventArgs e)
    {
        ExitRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OpenPatientContextMenu(FrameworkElement anchor, WorkListItem item, Point? point)
    {
        if ((DateTime.Now - _lastMenuOpenTime).TotalMilliseconds < 200)
            return;
        _lastMenuOpenTime = DateTime.Now;

        _contextSelectedCase = item;
        WorkListListView.SelectedItem = item;

        var options = new FlyoutShowOptions
        {
            ShowMode = FlyoutShowMode.Standard
        };
        if (point.HasValue)
        {
            options.Position = point.Value;
        }
        PatientContextMenu.ShowAt(anchor, options);
    }

    private void OnRowRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is WorkListItem item)
        {
            OpenPatientContextMenu(fe, item, e.GetPosition(fe));
            e.Handled = true;
        }
    }

    private void OnRowContextRequested(UIElement sender, ContextRequestedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is WorkListItem item)
        {
            Point? pt = null;
            if (e.TryGetPosition(fe, out var p)) pt = p;
            OpenPatientContextMenu(fe, item, pt);
            e.Handled = true;
        }
    }

    private void OnWorkListRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (e.Handled) return;
        var item = (e.OriginalSource as FrameworkElement)?.DataContext as WorkListItem
                   ?? WorkListListView.SelectedItem as WorkListItem;
        if (item != null)
        {
            OpenPatientContextMenu(WorkListListView, item, e.GetPosition(WorkListListView));
            e.Handled = true;
        }
    }

    private void OnPinnedPatientTabClicked(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is WorkListItem item)
        {
            var match = _allCases.FirstOrDefault(c => c.PatientName == item.PatientName) ?? item;
            WorkListListView.SelectedItem = match;
            OpenPatientContextMenu(fe, match, null);
        }
    }

    private void OnMenuAppointmentsClicked(object sender, RoutedEventArgs e)
    {
        PatientContextMenu?.Hide();
        if (_contextSelectedCase != null)
        {
            OpenClinicalOperationModal(_contextSelectedCase, "Appointments");
        }
    }

    private void OnMenuRegistrationClicked(object sender, RoutedEventArgs e)
    {
        PatientContextMenu?.Hide();
        if (_contextSelectedCase != null)
        {
            OpenClinicalOperationModal(_contextSelectedCase, "Registration");
        }
    }

    private void OnMenuEncountersClicked(object sender, RoutedEventArgs e)
    {
        PatientContextMenu?.Hide();
        if (_contextSelectedCase != null)
        {
            OpenClinicalOperationModal(_contextSelectedCase, "Encounters");
        }
    }

    private void OnMenuPatientAccountClicked(object sender, RoutedEventArgs e)
    {
        PatientContextMenu?.Hide();
        if (_contextSelectedCase != null)
        {
            OpenClinicalOperationModal(_contextSelectedCase, "Patient Account");
        }
    }

    private void OnMenuChargeEntryClicked(object sender, RoutedEventArgs e)
    {
        PatientContextMenu?.Hide();
        if (_contextSelectedCase != null)
        {
            OpenClinicalOperationModal(_contextSelectedCase, "Charge Entry");
        }
    }

    private void OnMenuHistoryClicked(object sender, RoutedEventArgs e)
    {
        PatientContextMenu?.Hide();
        if (_contextSelectedCase != null)
        {
            OpenClinicalOperationModal(_contextSelectedCase, "History");
        }
    }

    private void OnMenuKeepOpenClicked(object sender, RoutedEventArgs e)
    {
        PatientContextMenu?.Hide();
        if (_contextSelectedCase != null)
        {
            _contextSelectedCase.IsPinned = !_contextSelectedCase.IsPinned;
            if (_contextSelectedCase.IsPinned)
            {
                if (!_pinnedPatients.Any(p => p.PatientName == _contextSelectedCase.PatientName))
                {
                    _pinnedPatients.Add(_contextSelectedCase);
                }
                ShowToast($"📌 Patient '{_contextSelectedCase.PatientName}' pinned to active quick-switch bar.");
            }
            else
            {
                var existing = _pinnedPatients.FirstOrDefault(p => p.PatientName == _contextSelectedCase.PatientName);
                if (existing != null) _pinnedPatients.Remove(existing);
                ShowToast($"Patient '{_contextSelectedCase.PatientName}' unpinned.");
            }
        }
    }

    private void OnMenuCloseClicked(object sender, RoutedEventArgs e)
    {
        PatientContextMenu?.Hide();
        if (_contextSelectedCase != null)
        {
            var closed = _contextSelectedCase;
            _displayedCases.Remove(closed);
            var existing = _pinnedPatients.FirstOrDefault(p => p.PatientName == closed.PatientName);
            if (existing != null) _pinnedPatients.Remove(existing);

            ShowToast($"Case for '{closed.PatientName}' ({closed.AccessionNumber}) closed.", () =>
            {
                _displayedCases.Insert(0, closed);
                WorkListListView.SelectedItem = closed;
            });
        }
    }

    private void OpenClinicalOperationModal(WorkListItem item, string operation)
    {
        _contextSelectedCase = item;
        _activeOperation = operation;

        if (ModalContextPatientName != null) ModalContextPatientName.Text = item.PatientName;
        if (ModalContextMrnFin != null) ModalContextMrnFin.Text = $"{item.MRN} / {item.FIN}";
        if (ModalContextProcedure != null) ModalContextProcedure.Text = $"{item.ProcedureName} ({item.AccessionNumber})";
        if (ModalContextUnit != null) ModalContextUnit.Text = $"{item.NurseUnit} ({item.Status})";

        // Populate sub-panel data
        if (ApptProcedureText != null) ApptProcedureText.Text = item.ProcedureName;
        if (ApptStatusText != null) ApptStatusText.Text = $"{item.Priority} / {item.Status}";
        if (ApptRequestedText != null) ApptRequestedText.Text = item.RequestedDateTime;
        if (ApptLocationText != null) ApptLocationText.Text = $"Radiology Suite 2 - {item.NurseUnit}";

        if (RegNameInput != null) RegNameInput.Text = item.PatientName;

        if (EncounterFinText != null) EncounterFinText.Text = item.FIN;
        if (EncounterUnitText != null) EncounterUnitText.Text = $"{item.NurseUnit} (Bed 14)";

        if (ChargeProcedureText != null) ChargeProcedureText.Text = item.ProcedureName;
        if (ChargeAccessionText != null) ChargeAccessionText.Text = item.AccessionNumber;
        if (ChargeUnitText != null) ChargeUnitText.Text = item.NurseUnit;

        if (HistOrderText != null) HistOrderText.Text = $"Order Placed: {item.ProcedureName}";

        SwitchOperationTab(operation);

        if (ClinicalOperationModalOverlay != null)
        {
            ClinicalOperationModalOverlay.Visibility = Visibility.Visible;
        }
    }

    private void SwitchOperationTab(string opName)
    {
        _activeOperation = opName;
        if (ClinicalOperationModalTitleText != null && _contextSelectedCase != null)
        {
            ClinicalOperationModalTitleText.Text = $"AxioVital Millennium — {opName} — {_contextSelectedCase.PatientName}";
        }

        // Reset tab button styles
        SetTabStyle(OpTabAppointmentsBtn, opName == "Appointments");
        SetTabStyle(OpTabRegistrationBtn, opName == "Registration");
        SetTabStyle(OpTabEncountersBtn, opName == "Encounters");
        SetTabStyle(OpTabAccountBtn, opName == "Patient Account");
        SetTabStyle(OpTabChargeBtn, opName == "Charge Entry");
        SetTabStyle(OpTabHistoryBtn, opName == "History");

        if (AppointmentsPanel != null) AppointmentsPanel.Visibility = (opName == "Appointments") ? Visibility.Visible : Visibility.Collapsed;
        if (RegistrationPanel != null) RegistrationPanel.Visibility = (opName == "Registration") ? Visibility.Visible : Visibility.Collapsed;
        if (EncountersPanel != null) EncountersPanel.Visibility = (opName == "Encounters") ? Visibility.Visible : Visibility.Collapsed;
        if (PatientAccountPanel != null) PatientAccountPanel.Visibility = (opName == "Patient Account") ? Visibility.Visible : Visibility.Collapsed;
        if (ChargeEntryPanel != null) ChargeEntryPanel.Visibility = (opName == "Charge Entry") ? Visibility.Visible : Visibility.Collapsed;
        if (HistoryPanel != null) HistoryPanel.Visibility = (opName == "History") ? Visibility.Visible : Visibility.Collapsed;

        if (OperationActionPrimaryButton != null)
        {
            OperationActionPrimaryButton.Content = opName switch
            {
                "Appointments" => "Check-In Patient",
                "Registration" => "Save Registration",
                "Encounters" => "View Encounter",
                "Patient Account" => "Post Payment",
                "Charge Entry" => "Post & Finalize Charge",
                _ => "Apply"
            };
        }
    }

    private void SetTabStyle(Button? btn, bool isActive)
    {
        if (btn == null) return;
        btn.Background = isActive ? new SolidColorBrush(Microsoft.UI.Colors.White) : new SolidColorBrush(Windows.UI.Color.FromArgb(255, 226, 232, 240));
        btn.Foreground = isActive ? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 10, 76, 132)) : new SolidColorBrush(Windows.UI.Color.FromArgb(255, 71, 85, 105));
        btn.FontWeight = isActive ? Microsoft.UI.Text.FontWeights.Bold : Microsoft.UI.Text.FontWeights.Normal;
        btn.BorderBrush = isActive ? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 10, 76, 132)) : new SolidColorBrush(Windows.UI.Color.FromArgb(255, 203, 213, 225));
    }

    private void OnOpTabAppointmentsClicked(object sender, RoutedEventArgs e) => SwitchOperationTab("Appointments");
    private void OnOpTabRegistrationClicked(object sender, RoutedEventArgs e) => SwitchOperationTab("Registration");
    private void OnOpTabEncountersClicked(object sender, RoutedEventArgs e) => SwitchOperationTab("Encounters");
    private void OnOpTabAccountClicked(object sender, RoutedEventArgs e) => SwitchOperationTab("Patient Account");
    private void OnOpTabChargeClicked(object sender, RoutedEventArgs e) => SwitchOperationTab("Charge Entry");
    private void OnOpTabHistoryClicked(object sender, RoutedEventArgs e) => SwitchOperationTab("History");

    private void OnCloseClinicalOperationModalClicked(object sender, RoutedEventArgs e)
    {
        if (ClinicalOperationModalOverlay != null)
        {
            ClinicalOperationModalOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void OnOperationDialogBackdropPressed(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, ClinicalOperationModalOverlay))
        {
            ClinicalOperationModalOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void OnOperationDialogContentPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private void OnOpenFullChartClicked(object sender, RoutedEventArgs e)
    {
        if (ClinicalOperationModalOverlay != null) ClinicalOperationModalOverlay.Visibility = Visibility.Collapsed;
        if (_contextSelectedCase != null)
        {
            PatientOperationRequested?.Invoke(this, new PatientOperationEventArgs
            {
                PatientName = _contextSelectedCase.PatientName,
                Operation = _activeOperation,
                CaseItem = _contextSelectedCase
            });
            PatientSelected?.Invoke(this, new PatientSelectedEventArgs { PatientName = _contextSelectedCase.PatientName });
        }
    }

    private void OnOperationPrimaryActionClicked(object sender, RoutedEventArgs e)
    {
        switch (_activeOperation)
        {
            case "Appointments":
                OnConfirmAppointmentClicked(sender, e);
                break;
            case "Registration":
                OnSaveRegistrationClicked(sender, e);
                break;
            case "Encounters":
                OnViewEncounterDetailsClicked(sender, e);
                break;
            case "Patient Account":
                OnPostPaymentClicked(sender, e);
                break;
            case "Charge Entry":
                OnPostChargeClicked(sender, e);
                break;
            default:
                OnCloseClinicalOperationModalClicked(sender, e);
                break;
        }
    }

    private void OnConfirmAppointmentClicked(object sender, RoutedEventArgs e)
    {
        if (_contextSelectedCase != null)
        {
            _contextSelectedCase.Status = "Checked-In";
            if (ClinicalOperationModalOverlay != null) ClinicalOperationModalOverlay.Visibility = Visibility.Collapsed;
            ShowToast($"Patient '{_contextSelectedCase.PatientName}' checked in for {_contextSelectedCase.ProcedureName}.");
        }
    }

    private void OnRescheduleExamClicked(object sender, RoutedEventArgs e)
    {
        if (_contextSelectedCase != null)
        {
            _contextSelectedCase.RequestedDateTime = DateTime.Now.AddDays(1).ToString("M/d/yyyy h:mm tt");
            _contextSelectedCase.Status = "Rescheduled";
            if (ClinicalOperationModalOverlay != null) ClinicalOperationModalOverlay.Visibility = Visibility.Collapsed;
            ShowToast($"Exam for '{_contextSelectedCase.PatientName}' rescheduled to {_contextSelectedCase.RequestedDateTime}.");
        }
    }

    private void OnScheduleNewExamClicked(object sender, RoutedEventArgs e)
    {
        if (_contextSelectedCase != null)
        {
            ShowToast($"Follow-up imaging order requested for '{_contextSelectedCase.PatientName}'.");
        }
    }

    private void OnSaveRegistrationClicked(object sender, RoutedEventArgs e)
    {
        if (_contextSelectedCase != null)
        {
            if (RegNameInput != null && !string.IsNullOrWhiteSpace(RegNameInput.Text))
            {
                _contextSelectedCase.PatientName = RegNameInput.Text.Trim();
            }
            if (ClinicalOperationModalOverlay != null) ClinicalOperationModalOverlay.Visibility = Visibility.Collapsed;
            ShowToast($"Registration updated for '{_contextSelectedCase.PatientName}'.");
        }
    }

    private void OnPrintFaceSheetClicked(object sender, RoutedEventArgs e)
    {
        if (_contextSelectedCase != null)
        {
            ShowToast($"Face sheet sent to clinic printer for '{_contextSelectedCase.PatientName}'.");
        }
    }

    private void OnViewEncounterDetailsClicked(object sender, RoutedEventArgs e)
    {
        if (ClinicalOperationModalOverlay != null) ClinicalOperationModalOverlay.Visibility = Visibility.Collapsed;
        ShowSelectedCaseDetails();
    }

    private void OnNewAdmissionClicked(object sender, RoutedEventArgs e)
    {
        if (_contextSelectedCase != null)
        {
            ShowToast($"New Inpatient admission created for '{_contextSelectedCase.PatientName}'.");
        }
    }

    private void OnPostPaymentClicked(object sender, RoutedEventArgs e)
    {
        if (AccountPatientBalText != null) AccountPatientBalText.Text = "$0.00";
        if (ClinicalOperationModalOverlay != null) ClinicalOperationModalOverlay.Visibility = Visibility.Collapsed;
        if (_contextSelectedCase != null)
        {
            ShowToast($"Payment of $250.00 posted for '{_contextSelectedCase.PatientName}'. Balance cleared.");
        }
    }

    private void OnVerifyInsuranceClicked(object sender, RoutedEventArgs e)
    {
        ShowToast("Insurance eligibility verified: Active — BCBS PPO (In-Network).");
    }

    private void OnPrintStatementClicked(object sender, RoutedEventArgs e)
    {
        if (_contextSelectedCase != null)
        {
            ShowToast($"Statement generated for '{_contextSelectedCase.PatientName}'.");
        }
    }

    private async void OnPostChargeClicked(object sender, RoutedEventArgs e)
    {
        if (_contextSelectedCase != null)
        {
            _contextSelectedCase.Status = "Final";
            if (_contextSelectedCase.CaseId.HasValue)
            {
                var service = _carePathwayService ?? App.Services?.GetService<ICarePathwayClientService>();
                if (service != null)
                {
                    try
                    {
                        await service.UpdateCaseStatusAsync(_contextSelectedCase.CaseId.Value, new UpdateCarePathwayStatusRequest { Status = "Final" });
                    }
                    catch { }
                }
            }

            if (ClinicalOperationModalOverlay != null) ClinicalOperationModalOverlay.Visibility = Visibility.Collapsed;
            ShowToast($"Charge of $450.00 posted for '{_contextSelectedCase.PatientName}' ({_contextSelectedCase.ProcedureName}).");
        }
    }

    private void OnHoldChargeClicked(object sender, RoutedEventArgs e)
    {
        if (ClinicalOperationModalOverlay != null) ClinicalOperationModalOverlay.Visibility = Visibility.Collapsed;
        if (_contextSelectedCase != null)
        {
            ShowToast($"Charge held for batch audit review for '{_contextSelectedCase.PatientName}'.");
        }
    }

    private void OnExportHistoryClicked(object sender, RoutedEventArgs e)
    {
        if (_contextSelectedCase != null)
        {
            ShowToast($"Audit history exported as PDF for '{_contextSelectedCase.PatientName}'.");
        }
    }

    private void OnFilterHistoryClicked(object sender, RoutedEventArgs e)
    {
        ShowToast("Displaying all 14 clinical and order events.");
    }

    private void ShowToast(string message, Action? undoAction = null)
    {
        if (ToastBanner == null || ToastMessageText == null) return;
        _currentUndoAction = undoAction;
        ToastMessageText.Text = message;
        if (ToastUndoButton != null)
        {
            ToastUndoButton.Visibility = undoAction != null ? Visibility.Visible : Visibility.Collapsed;
        }
        ToastBanner.Visibility = Visibility.Visible;

        _toastTimer?.Stop();
        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) };
        _toastTimer.Tick += (s, e) =>
        {
            _toastTimer?.Stop();
            if (ToastBanner != null) ToastBanner.Visibility = Visibility.Collapsed;
        };
        _toastTimer.Start();
    }

    private void OnToastUndoClicked(object sender, RoutedEventArgs e)
    {
        _currentUndoAction?.Invoke();
        _currentUndoAction = null;
        if (ToastBanner != null) ToastBanner.Visibility = Visibility.Collapsed;
    }

    private void OnToastCloseClicked(object sender, RoutedEventArgs e)
    {
        if (ToastBanner != null) ToastBanner.Visibility = Visibility.Collapsed;
    }
}

public class WorkListItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public Guid? CaseId { get; set; }

    private string _patientName = string.Empty;
    public string PatientName
    {
        get => _patientName;
        set { if (_patientName != value) { _patientName = value; OnPropertyChanged(); } }
    }

    public bool HasAllergies { get; set; } = true;
    public string PatientType { get; set; } = "Inpatient";
    public string ProcedureName { get; set; } = string.Empty;
    public string AccessionNumber { get; set; } = string.Empty;
    public string Priority { get; set; } = "Routine";

    private string _requestedDateTime = string.Empty;
    public string RequestedDateTime
    {
        get => _requestedDateTime;
        set { if (_requestedDateTime != value) { _requestedDateTime = value; OnPropertyChanged(); } }
    }

    private string _statusDateTime = string.Empty;
    public string StatusDateTime
    {
        get => _statusDateTime;
        set { if (_statusDateTime != value) { _statusDateTime = value; OnPropertyChanged(); } }
    }

    private string _status = "Ordered";
    public string Status
    {
        get => _status;
        set { if (_status != value) { _status = value; OnPropertyChanged(); } }
    }

    public string NurseUnit { get; set; } = string.Empty;
    public string MRN { get; set; } = string.Empty;
    public string FIN { get; set; } = string.Empty;

    private SolidColorBrush _backgroundBrush = new SolidColorBrush(Microsoft.UI.Colors.White);
    public SolidColorBrush BackgroundBrush
    {
        get => _backgroundBrush;
        set { if (_backgroundBrush != value) { _backgroundBrush = value; OnPropertyChanged(); } }
    }

    private bool _isPinned = false;
    public bool IsPinned
    {
        get => _isPinned;
        set
        {
            if (_isPinned != value)
            {
                _isPinned = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(PinnedVisibility));
            }
        }
    }

    public Visibility PinnedVisibility => IsPinned ? Visibility.Visible : Visibility.Collapsed;
}

public class PatientOperationEventArgs : EventArgs
{
    public string PatientName { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public WorkListItem? CaseItem { get; set; }
}

