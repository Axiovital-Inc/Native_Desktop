using AxioVital.Desktop.Models;
using AxioVital.Desktop.Models.Contracts;
using AxioVital.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace AxioVital.Desktop.Views;

/// <summary>
/// Main application view containing patient profile, clinical Message Center, dynamic Chrome-like multi-tab navigation, and workspace views.
/// </summary>
public partial class MainPage : Page
{
    public ObservableCollection<MainTabModel> OpenTabs { get; set; } = new();

    public MainPage()
    {
        this.InitializeComponent();

        this.DataContext = this;

        // Hook up patient selection from patient list
        if (PatientListViewControl != null)
        {
            PatientListViewControl.PatientSelected += (s, e) =>
            {
                if (e.Patient != null)
                {
                    ShowPatientProfile(e.Patient);
                }
                else
                {
                    ShowPatientProfileByName(e.PatientName);
                }
            };
            PatientListViewControl.NewPatientRequested += (s, e) =>
            {
                OpenPatientDetailsPopupForNew();
            };
        }

        // Hook up Patient Details F9 Popup events
        if (PatientDetailsPopupControl != null)
        {
            PatientDetailsPopupControl.CloseRequested += (s, e) => ClosePatientDetailsPopup();
            PatientDetailsPopupControl.PatientCreated += async (s, newPatient) =>
            {
                ClosePatientDetailsPopup();
                if (PatientListViewControl != null)
                {
                    await PatientListViewControl.LoadPatientsAsync();
                }
                ShowPatientProfile(newPatient);
            };
            PatientDetailsPopupControl.PatientUpdated += async (s, updatedPatient) =>
            {
                ClosePatientDetailsPopup();
                if (PatientListViewControl != null)
                {
                    await PatientListViewControl.LoadPatientsAsync();
                }
                ShowPatientProfile(updatedPatient);
            };
        }

        // Hook up Bed Transfer Popup events
        if (BedTransferPopupControl != null)
        {
            BedTransferPopupControl.CloseRequested += (s, e) => CloseBedTransferPopup();
            BedTransferPopupControl.TransferSaved += (s, e) =>
            {
                // Bed transfer saved confirmation
            };
        }

        // Hook up Pending Transfer / Facility Transfer Warning Popup events
        if (PendingTransferWarningPopupControl != null)
        {
            PendingTransferWarningPopupControl.CloseRequested += (s, e) => ClosePendingTransferWarningPopup();
        }

        // Hook up View Encounter Popup events
        if (ViewEncounterPopupControl != null)
        {
            ViewEncounterPopupControl.CloseRequested += (s, e) => CloseViewEncounterPopup();
        }

        // Hook up Developer Panel events
        if (DeveloperPanelControl != null)
        {
            DeveloperPanelControl.ReturnToAxioVitalRequested += (s, e) => CloseDeveloperPanel();
            DeveloperPanelControl.LogoutRequested += (s, e) => PerformLogout();
        }

        // Hook up Care Pathways / AxioVital Imaging full-screen events
        if (CarePathwaysViewControl != null)
        {
            CarePathwaysViewControl.ExitRequested += (s, e) => CloseCarePathwaysView();
            CarePathwaysViewControl.PatientSelected += (s, e) =>
            {
                CloseCarePathwaysView();
                ShowPatientProfileByName(e.PatientName);
            };
            CarePathwaysViewControl.PatientOperationRequested += (s, e) =>
            {
                CloseCarePathwaysView();
                ShowPatientProfileByName(e.PatientName);
                if (e.Operation == "Registration")
                {
                    PatientProfileViewControl?.SelectSection("patient_info");
                }
                else if (e.Operation == "History")
                {
                    PatientProfileViewControl?.SelectSection("histories");
                }
                else if (e.Operation == "Encounters")
                {
                    PatientProfileViewControl?.SelectSection("interactive_view");
                }
            };
        }

        // Hook up File Manager / Document Profiler events
        if (FileManagerViewControl != null)
        {
            FileManagerViewControl.CloseRequested += (s, e) => CloseFileManagerView();
        }

        // Hook up Discharge List events
        if (DischargeListViewControl != null)
        {
            DischargeListViewControl.PatientSelected += (s, e) =>
            {
                ShowPatientProfileByName(e.PatientName);
            };
        }

        // Hook up Referrals & Transfer List events
        if (ReferralsTransferListViewControl != null)
        {
            ReferralsTransferListViewControl.PatientSelected += (s, e) =>
            {
                ShowPatientProfileByName(e.PatientName);
            };
        }

        // Hook up Message Center events
        if (MessageCenterViewControl != null)
        {
            MessageCenterViewControl.PatientSelected += (s, patientName) =>
            {
                ShowPatientProfileByName(patientName);
            };
        }

        // Hook up Customised Organizer events
        if (CustomisedViewControl != null)
        {
            CustomisedViewControl.DefaultOrganizerNavigated += (s, defaultView) =>
            {
                NavigateToOrganizerView(defaultView);
            };
        }

        // Open Patient Profile and Dashboard view directly on launch
        ShowPatientProfileByName("JOHN DOE");
        ShowDashboardView();

        // Initialize Live Clock in Permanent Footer
        UpdateFooterDateTime();
        var timer = new DispatcherTimer();
        timer.Interval = TimeSpan.FromSeconds(1);
        timer.Tick += (s, e) => UpdateFooterDateTime();
        timer.Start();

        this.Loaded += (s, e) =>
        {
            try
            {
                if (App.MainWindowInstance != null && AppTitleDragArea != null)
                {
                    App.MainWindowInstance.SetTitleBar(AppTitleDragArea);
                }
                UpdateTitleBarRightInset();
                App.MainWindowInstance?.SetTitleBarTheme(false);

                if (this.XamlRoot != null)
                {
                    this.XamlRoot.Changed += (sender, args) => UpdateTitleBarRightInset();
                }
                if (TopRibbonBarGrid != null)
                {
                    TopRibbonBarGrid.SizeChanged += (sender, args) => UpdateTitleBarRightInset();
                }
            }
            catch { }

            UpdateUserIdentityDisplay();
            FocusSearchBox();
            if (PatientProfileViewControl != null)
            {
                PatientProfileViewControl.MedicationListRequested += (sender, args) => OpenMedicationListPopup();
            }
            if (NotificationsViewControl != null)
            {
                NotificationsViewControl.CloseRequested += (sender, args) => ShowPatientProfileByName("JOHN DOE");
            }
        };

        this.KeyDown += (s, e) =>
        {
            if ((e.Key == Windows.System.VirtualKey.Space || e.Key == Windows.System.VirtualKey.F) && Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down))
            {
                FocusSearchBox();
                e.Handled = true;
            }
            else if (e.Key == Windows.System.VirtualKey.F9)
            {
                TogglePatientDetailsPopup();
                e.Handled = true;
            }
            else if (e.Key == Windows.System.VirtualKey.F11)
            {
                OnFullScreenButtonClick(this, new RoutedEventArgs());
                e.Handled = true;
            }
            else if (e.Key == Windows.System.VirtualKey.F12)
            {
                if (IsDeveloperPanelOpen)
                {
                    CloseDeveloperPanel();
                }
                else
                {
                    OpenDeveloperPanel();
                }
                e.Handled = true;
            }
            else if (e.Key == Windows.System.VirtualKey.Escape && IsDeveloperPanelOpen)
            {
                CloseDeveloperPanel();
                e.Handled = true;
            }
            else if (e.Key == Windows.System.VirtualKey.Escape && IsCarePathwaysOpen)
            {
                CloseCarePathwaysView();
                e.Handled = true;
            }
            else if (e.Key == Windows.System.VirtualKey.Escape && _isPageFullScreen)
            {
                ExitPageFullScreen();
                e.Handled = true;
            }
        };
    }

    private void UpdateFooterDateTime()
    {
        if (FooterDateTimeText != null)
        {
            FooterDateTimeText.Text = DateTime.Now.ToString("MM/dd/yyyy hh:mm tt");
        }
    }

    public void OpenOrActivateTab(string id, string title, string headerTitle, UIElement? targetView, bool isCloseable = true)
    {
        var existing = OpenTabs.FirstOrDefault(t => t.Id == id);
        if (existing == null)
        {
            existing = new MainTabModel
            {
                Id = id,
                Title = title,
                HeaderTitle = headerTitle,
                IsActive = true,
                IsCloseable = isCloseable
            };
            OpenTabs.Add(existing);
        }

        foreach (var tab in OpenTabs)
        {
            tab.IsActive = (tab.Id == id);
        }

        if (HeaderTitleText != null)
        {
            HeaderTitleText.Text = headerTitle;
        }

        if (PatientDemographicBanner != null)
        {
            PatientDemographicBanner.Visibility = (id == "patient_profile") ? Visibility.Visible : Visibility.Collapsed;
        }

        if (PatientProfileViewControl != null) PatientProfileViewControl.Visibility = (targetView == PatientProfileViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (PatientListViewControl != null) PatientListViewControl.Visibility = (targetView == PatientListViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (MessageCenterViewControl != null) MessageCenterViewControl.Visibility = (targetView == MessageCenterViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (LabsViewControl != null) LabsViewControl.Visibility = (targetView == LabsViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (SchedulerViewControl != null) SchedulerViewControl.Visibility = (targetView == SchedulerViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (OngoingActivitiesViewControl != null) OngoingActivitiesViewControl.Visibility = (targetView == OngoingActivitiesViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (CustomisedViewControl != null) CustomisedViewControl.Visibility = (targetView == CustomisedViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (QualityMeasuresViewControl != null) QualityMeasuresViewControl.Visibility = (targetView == QualityMeasuresViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (PhysicianHandoffViewControl != null) PhysicianHandoffViewControl.Visibility = (targetView == PhysicianHandoffViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (UpToDateViewControl != null) UpToDateViewControl.Visibility = (targetView == UpToDateViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (AnalyticsViewControl != null) AnalyticsViewControl.Visibility = (targetView == AnalyticsViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (GrowthChartViewControl != null) GrowthChartViewControl.Visibility = (targetView == GrowthChartViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (HistoriesChartViewControl != null) HistoriesChartViewControl.Visibility = (targetView == HistoriesChartViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (NotificationsViewControl != null) NotificationsViewControl.Visibility = (targetView == NotificationsViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (DischargeListViewControl != null) DischargeListViewControl.Visibility = (targetView == DischargeListViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (ReferralsTransferListViewControl != null) ReferralsTransferListViewControl.Visibility = (targetView == ReferralsTransferListViewControl) ? Visibility.Visible : Visibility.Collapsed;
        if (PatientDashboardViewControl != null) PatientDashboardViewControl.Visibility = (targetView == PatientDashboardViewControl) ? Visibility.Visible : Visibility.Collapsed;

        if (targetView is FrameworkElement fe)
        {
            AnimateViewEntrance(fe);
        }
    }

    private bool _isCernerFocusView = false;

    public void ToggleCernerFocusView()
    {
        _isCernerFocusView = !_isCernerFocusView;
        var vis = _isCernerFocusView ? Visibility.Collapsed : Visibility.Visible;

        if (TopRibbonBarGrid != null) TopRibbonBarGrid.Visibility = vis;
        if (SubNavBarGrid != null) SubNavBarGrid.Visibility = vis;
        if (CategoryBarGrid != null) CategoryBarGrid.Visibility = vis;
        if (TabStripBarGrid != null) TabStripBarGrid.Visibility = vis;
        if (PermanentFooterBar != null) PermanentFooterBar.Visibility = vis;
    }

    private void AnimateViewEntrance(FrameworkElement element)
    {
        try
        {
            var storyboard = new Microsoft.UI.Xaml.Media.Animation.Storyboard();

            var opacityAnim = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
            {
                From = 0.0,
                To = 1.0,
                Duration = new Duration(TimeSpan.FromMilliseconds(180)),
                EasingFunction = new Microsoft.UI.Xaml.Media.Animation.CubicEase { EasingMode = Microsoft.UI.Xaml.Media.Animation.EasingMode.EaseOut }
            };
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(opacityAnim, element);
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(opacityAnim, "Opacity");
            storyboard.Children.Add(opacityAnim);

            var translate = new TranslateTransform();
            element.RenderTransform = translate;
            var translateAnim = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
            {
                From = 6,
                To = 0,
                Duration = new Duration(TimeSpan.FromMilliseconds(180)),
                EasingFunction = new Microsoft.UI.Xaml.Media.Animation.CubicEase { EasingMode = Microsoft.UI.Xaml.Media.Animation.EasingMode.EaseOut }
            };
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(translateAnim, translate);
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(translateAnim, "Y");
            storyboard.Children.Add(translateAnim);

            storyboard.Begin();
        }
        catch { }
    }

    private void OnTabStripItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is MainTabModel tab)
        {
            SwitchToTab(tab.Id);
        }
    }

    private void SwitchToTab(string tabId)
    {
        switch (tabId)
        {
            case "patient_list":
                ShowPatientListView();
                break;
            case "patient_profile":
                ShowPatientProfileView();
                break;
            case "message_center":
                ShowMessageCenterView();
                break;
            case "labs":
                ShowLabsView();
                break;
            case "orders":
                ShowOrdersView();
                break;
            case "scheduler":
                ShowSchedulerView();
                break;
            case "ongoing_activities":
                ShowOngoingActivitiesView();
                break;
            case "customised":
                ShowCustomisedView();
                break;
            case "quality_measures":
                ShowQualityMeasuresView();
                break;
            case "physician_handoff":
                ShowPhysicianHandoffView();
                break;
            case "uptodate":
                ShowUpToDateView();
                break;
            case "analytics":
                ShowAnalyticsView();
                break;
            case "care_workflow":
                ShowCareWorkflowView();
                break;
            case "care_pathways":
                ShowCarePathwaysView();
                break;
            case "dashboard":
                ShowDashboardView();
                break;
            case "reports":
                ShowReportsView();
                break;
            case "home":
                ShowHomeView();
                break;
            case "discharge_list":
                ShowDischargeListView();
                break;
            case "referrals_transfer":
                ShowReferralsTransferListView();
                break;
            case "notifications":
                ShowNotificationsView();
                break;
            case "growth_chart":
                ShowGrowthChartView();
                break;
            case "histories_chart":
                ShowHistoriesChartView();
                break;
        }
    }

    private void OnTabCloseButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement element && element.Tag is string tabId)
        {
            CloseTab(tabId);
        }
    }

    private void OnTabClosePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is FrameworkElement element && element.Tag is string tabId)
        {
            CloseTab(tabId);
        }
    }

    public void CloseTab(string tabId)
    {
        var tabToClose = OpenTabs.FirstOrDefault(t => t.Id == tabId);
        if (tabToClose == null) return;

        int index = OpenTabs.IndexOf(tabToClose);
        bool wasActive = tabToClose.IsActive;

        OpenTabs.Remove(tabToClose);

        if (wasActive && OpenTabs.Count > 0)
        {
            int nextIndex = Math.Min(index, OpenTabs.Count - 1);
            SwitchToTab(OpenTabs[nextIndex].Id);
        }
    }

    private void OnHomeTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowHomeView();
    }

    private void OnMessageCenterTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowMessageCenterView();
    }

    private void OnPatientListTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowPatientListView();
    }

    private void OnPhysicianHandoffTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowPhysicianHandoffView();
    }

    private void OnCareWorkflowTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowCareWorkflowView();
    }

    private void OnQualityMeasuresTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowQualityMeasuresView();
    }

    private void OnSecondLevelMoreButtonClicked(object sender, RoutedEventArgs e)
    {
        ShowCustomisedView();
    }

    private void OnReportsTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowReportsView();
    }

    private void OnUpToDateTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowUpToDateView();
    }

    private void OnOngoingActivitiesTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowOngoingActivitiesView();
    }

    private void OnDashboardTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowDashboardView();
    }

    private void OnSchedulerTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowSchedulerView();
    }

    private void OnOrderSetsTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowOrdersView();
    }

    private void OnCarePathwaysTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowCarePathwaysView();
    }

    private void OnLabsTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowLabsView();
    }

    private void OnAnalyticsTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowAnalyticsView();
    }

    public void ShowFileManagerView()
    {
        OpenFileManagerView();
    }

    private void ResetAllRibbonTabHighlights()
    {
        var neutralColor = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 51, 51));
        var catNeutralColor = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 68, 68, 68));

        // Level 2 SubNavBar
        ResetTabItem(MessageCenterTabBorder, MessageCenterTabText, neutralColor);
        ResetTabItem(PatientListTabBorder, PatientListTabText, neutralColor);
        ResetTabItem(PhysicianHandoffTabBorder, PhysicianHandoffTabText, neutralColor);
        ResetTabItem(CareWorkflowTabBorder, CareWorkflowTabText, neutralColor);
        ResetTabItem(QualityMeasuresTabBorder, QualityMeasuresTabText, neutralColor);
        ResetTabItem(ReportsTabBorder, ReportsTabText, neutralColor);
        ResetTabItem(UpToDateTabBorder, UpToDateTabText, neutralColor);
        ResetTabItem(OngoingActivitiesTabBorder, OngoingActivitiesTabText, neutralColor);

        // Level 3 CategoryBar
        ResetTabItem(DashboardCategoryTabBorder, DashboardCategoryTabText, catNeutralColor);
        ResetTabItem(SchedulerCategoryTabBorder, SchedulerCategoryTabText, catNeutralColor);
        ResetTabItem(OrderSetsCategoryTabBorder, OrderSetsCategoryTabText, catNeutralColor);
        ResetTabItem(CarePathwaysCategoryTabBorder, CarePathwaysCategoryTabText, catNeutralColor);
        ResetTabItem(LabsCategoryTabBorder, LabsCategoryTabText, catNeutralColor);
        ResetTabItem(AnalyticsCategoryTabBorder, AnalyticsCategoryTabText, catNeutralColor);
    }

    private void ResetTabItem(Border? tabBorder, TextBlock? tabText, SolidColorBrush defaultColor)
    {
        if (tabBorder != null)
        {
            tabBorder.BorderBrush = null;
            tabBorder.BorderThickness = new Thickness(0);
        }
        if (tabText != null)
        {
            tabText.Foreground = defaultColor;
            tabText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        }
    }

    private void HighlightRibbonTabWithAnimation(Border? tabBorder, TextBlock? tabText)
    {
        ResetAllRibbonTabHighlights();

        if (tabBorder != null)
        {
            tabBorder.BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 101, 142));
            tabBorder.BorderThickness = new Thickness(0, 0, 0, 2.5);

            try
            {
                var storyboard = new Microsoft.UI.Xaml.Media.Animation.Storyboard();
                var anim = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
                {
                    From = 0.0,
                    To = 1.0,
                    Duration = new Duration(TimeSpan.FromMilliseconds(150)),
                    EasingFunction = new Microsoft.UI.Xaml.Media.Animation.CubicEase { EasingMode = Microsoft.UI.Xaml.Media.Animation.EasingMode.EaseOut }
                };
                Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(anim, tabBorder);
                Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(anim, "Opacity");
                storyboard.Children.Add(anim);
                storyboard.Begin();
            }
            catch { }
        }

        if (tabText != null)
        {
            tabText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 101, 142));
            tabText.FontWeight = Microsoft.UI.Text.FontWeights.Bold;
        }
    }

    public void ShowPatientListView()
    {
        HighlightRibbonTabWithAnimation(PatientListTabBorder, PatientListTabText);
        OpenOrActivateTab("patient_list", "Patient List", "Patient List", PatientListViewControl);
    }

    public void ShowPatientProfileView()
    {
        ShowPatientProfileByName(_currentSelectedPatientName);
    }

    public void ShowHomeView()
    {
        OpenOrActivateTab("home", "Home", "Home", PatientProfileViewControl);
    }

    public void ShowMessageCenterView()
    {
        HighlightRibbonTabWithAnimation(MessageCenterTabBorder, MessageCenterTabText);
        OpenOrActivateTab("message_center", "General Messages: JOHN DOE", "Message Center", MessageCenterViewControl);
    }

    public void ShowSchedulerView()
    {
        HighlightRibbonTabWithAnimation(SchedulerCategoryTabBorder, SchedulerCategoryTabText);
        OpenOrActivateTab("scheduler", "Appointment Reschedule Requests", "Appointment Reschedule Requests", SchedulerViewControl);
    }

    public void ShowOrdersView()
    {
        HighlightRibbonTabWithAnimation(OrderSetsCategoryTabBorder, OrderSetsCategoryTabText);
        OpenOrActivateTab("orders", "Orders", "Orders", LabsViewControl);
    }

    public void ShowLabsView()
    {
        HighlightRibbonTabWithAnimation(LabsCategoryTabBorder, LabsCategoryTabText);
        OpenOrActivateTab("labs", "Labs", "Labs", LabsViewControl);
    }

    public void ShowOngoingActivitiesView()
    {
        HighlightRibbonTabWithAnimation(OngoingActivitiesTabBorder, OngoingActivitiesTabText);
        OpenOrActivateTab("ongoing_activities", "Ongoing Activities", "Ongoing Activities", OngoingActivitiesViewControl);
    }

    public void ShowCustomisedView()
    {
        ResetAllRibbonTabHighlights();
        OpenOrActivateTab("customised", "Customised Organizer", "Customised Organizer", CustomisedViewControl);
    }

    public void NavigateToOrganizerView(string viewName)
    {
        switch (viewName)
        {
            case "Message Centre":
            case "Message Center":
                ShowMessageCenterView();
                break;
            case "Patient Overview":
                ShowPatientProfileView();
                break;
            case "Patient List":
                ShowPatientListView();
                break;
            case "Ambulatory Organizer":
                ShowOngoingActivitiesView();
                break;
            case "Dynamic Worklist":
                ShowCareWorkflowView();
                break;
            case "LearningLIVE":
                ShowUpToDateView();
                break;
            default:
                ShowMessageCenterView();
                break;
        }
    }

    public void ShowQualityMeasuresView()
    {
        HighlightRibbonTabWithAnimation(QualityMeasuresTabBorder, QualityMeasuresTabText);
        OpenOrActivateTab("quality_measures", "Quality Measures", "Quality Measures", QualityMeasuresViewControl);
    }

    public void ShowPhysicianHandoffView()
    {
        HighlightRibbonTabWithAnimation(PhysicianHandoffTabBorder, PhysicianHandoffTabText);
        OpenOrActivateTab("physician_handoff", "Physician Handoff", "Physician Handoff", PhysicianHandoffViewControl);
    }

    public void ShowUpToDateView()
    {
        HighlightRibbonTabWithAnimation(UpToDateTabBorder, UpToDateTabText);
        OpenOrActivateTab("uptodate", "UpToDate", "UpToDate", UpToDateViewControl);
    }

    public void ShowAnalyticsView()
    {
        HighlightRibbonTabWithAnimation(AnalyticsCategoryTabBorder, AnalyticsCategoryTabText);
        OpenOrActivateTab("analytics", "Analytics", "Analytics", AnalyticsViewControl);
    }

    public void ShowCareWorkflowView()
    {
        HighlightRibbonTabWithAnimation(CareWorkflowTabBorder, CareWorkflowTabText);
        OpenOrActivateTab("care_workflow", "Care Workflow", "Care Workflow", PatientProfileViewControl);
    }

    public void ShowReportsView()
    {
        HighlightRibbonTabWithAnimation(ReportsTabBorder, ReportsTabText);
        OpenOrActivateTab("reports", "Clinical Reports", "Reports", UpToDateViewControl);
    }

    public void ShowDashboardView()
    {
        HighlightRibbonTabWithAnimation(DashboardCategoryTabBorder, DashboardCategoryTabText);
        OpenOrActivateTab("dashboard", "Patient Dashboard", "Dashboard", PatientDashboardViewControl);
    }

    public void ShowCarePathwaysView()
    {
        HighlightRibbonTabWithAnimation(CarePathwaysCategoryTabBorder, CarePathwaysCategoryTabText);
        OpenCarePathwaysView();
    }

    public void ShowGrowthChartView()
    {
        OpenOrActivateTab("growth_chart", "Growth Chart", "Growth Chart", GrowthChartViewControl);
    }

    public void ShowHistoriesChartView()
    {
        OpenOrActivateTab("histories_chart", "Calendar Chart", "Historic Trends: Calendar Chart", HistoriesChartViewControl);
    }

    public void ShowNotificationsView()
    {
        OpenOrActivateTab("notifications", "Notifications", "Notifications", NotificationsViewControl);
    }

    public void ShowDischargeListView()
    {
        OpenOrActivateTab("discharge_list", "Discharge List", "Ambulatory: Discharge Patient List", DischargeListViewControl);
    }

    public void ShowReferralsTransferListView()
    {
        OpenOrActivateTab("referrals_transfer", "Referrals & Transfer", "Ambulatory: Referrals & Transfer Roster", ReferralsTransferListViewControl);
    }

    private void OnHomeButtonClick(object sender, RoutedEventArgs e)
    {
        ShowPatientProfileByName("JOHN DOE");
    }

    private void OnLockWorkstationClick(object sender, RoutedEventArgs e)
    {
        OpenMainLogoutConfirmDialog();
    }

    private void OnLedgerButtonClick(object sender, RoutedEventArgs e)
    {
        // Placeholder for ledger
    }

    private void OnNotificationsButtonClick(object sender, RoutedEventArgs e)
    {
        ShowNotificationsView();
    }

    private void OnAdminButtonClick(object sender, RoutedEventArgs e)
    {
        // Placeholder for admin
    }

    private void OnFullScreenButtonClick(object sender, RoutedEventArgs e)
    {
        if (App.IsKioskMode)
        {
            App.MainWindowInstance?.ToggleKioskMode();
        }
        else
        {
            TogglePageFullScreen();
        }
    }

    private void OnQuickSearchButtonClick(object sender, RoutedEventArgs e)
    {
        ToggleQuickPanel();
    }

    private void OnMoreOptionsButtonClick(object sender, RoutedEventArgs e)
    {
        ToggleDeveloperPanel();
    }

    public void ToggleDeveloperPanel()
    {
        if (IsDeveloperPanelOpen)
        {
            CloseDeveloperPanel();
        }
        else
        {
            OpenDeveloperPanel();
        }
    }

    public void UpdateTitleBarRightInset()
    {
        try
        {
            bool isFullScreenOrKiosk = App.IsKioskMode ||
                (App.MainWindowInstance?.AppWindow?.Presenter.Kind == Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen) ||
                _isPageFullScreen;

            if (isFullScreenOrKiosk)
            {
                if (CaptionControlsSpacerCol != null)
                {
                    CaptionControlsSpacerCol.Width = new GridLength(0);
                }
                if (CaptionButtonsSpacer != null)
                {
                    CaptionButtonsSpacer.Width = 0;
                    CaptionButtonsSpacer.Visibility = Visibility.Collapsed;
                }
                if (TopRibbonRightPanel != null)
                {
                    TopRibbonRightPanel.Margin = new Thickness(0, 0, 8, 0);
                }
            }
            else
            {
                double insetDips = 188;
                if (App.MainWindowInstance?.AppWindow?.TitleBar != null)
                {
                    int physicalRightInset = App.MainWindowInstance.AppWindow.TitleBar.RightInset;
                    if (physicalRightInset > 0)
                    {
                        double scale = this.XamlRoot?.RasterizationScale ?? 1.25;
                        double calculatedDips = physicalRightInset / scale;
                        insetDips = Math.Max(160, Math.Ceiling(calculatedDips));
                    }
                }

                if (CaptionControlsSpacerCol != null)
                {
                    CaptionControlsSpacerCol.Width = new GridLength(insetDips);
                }
                if (CaptionButtonsSpacer != null)
                {
                    CaptionButtonsSpacer.Width = insetDips;
                    CaptionButtonsSpacer.Visibility = Visibility.Visible;
                }
                if (TopRibbonRightPanel != null)
                {
                    TopRibbonRightPanel.Margin = new Thickness(0, 0, 10, 0);
                }
            }
        }
        catch { }
    }

    private void OnNotificationsTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ShowNotificationsView();
    }

    public bool IsPatientDetailsPopupOpen => PatientDetailsPopupOverlay != null && PatientDetailsPopupOverlay.Visibility == Visibility.Visible;

    public async void OpenPatientDetailsPopup()
    {
        if (PatientDetailsPopupOverlay != null)
        {
            if (_currentSelectedPatientId.HasValue && PatientDetailsPopupControl != null)
            {
                try
                {
                    var patientService = App.Services?.GetService<IPatientClientService>();
                    if (patientService != null)
                    {
                        var patient = await patientService.GetPatientByIdAsync(_currentSelectedPatientId.Value);
                        if (patient != null)
                        {
                            PatientDetailsPopupControl.LoadPatient(patient);
                        }
                    }
                }
                catch { }
            }

            PatientDetailsPopupOverlay.Visibility = Visibility.Visible;
            AnimateViewEntrance(PatientDetailsPopupOverlay);
        }
    }

    public void OpenPatientDetailsPopupForNew()
    {
        PatientDetailsPopupControl?.ResetForm();
        if (PatientDetailsPopupOverlay != null)
        {
            PatientDetailsPopupOverlay.Visibility = Visibility.Visible;
            AnimateViewEntrance(PatientDetailsPopupOverlay);
        }
    }

    public void ClosePatientDetailsPopup()
    {
        if (PatientDetailsPopupOverlay != null)
        {
            PatientDetailsPopupOverlay.Visibility = Visibility.Collapsed;
        }
    }

    public void TogglePatientDetailsPopup()
    {
        if (IsPatientDetailsPopupOpen)
        {
            ClosePatientDetailsPopup();
        }
        else
        {
            OpenPatientDetailsPopup();
        }
    }

    private void OnPatientDetailsDialogPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private void OnPatientDetailsPopupBackdropPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, PatientDetailsPopupOverlay))
        {
            ClosePatientDetailsPopup();
        }
    }

    public bool IsBedTransferPopupOpen => BedTransferPopupOverlay != null && BedTransferPopupOverlay.Visibility == Visibility.Visible;

    public void OpenBedTransferPopup(string patientId = "TTPTEST", string patientName = "PATIENT02")
    {
        if (BedTransferPopupOverlay != null)
        {
            BedTransferPopupControl?.SetCurrentDateTime();
            BedTransferPopupControl?.SetPatient(patientId, patientName);
            BedTransferPopupOverlay.Visibility = Visibility.Visible;
            AnimateViewEntrance(BedTransferPopupOverlay);
        }
    }

    public void CloseBedTransferPopup()
    {
        if (BedTransferPopupOverlay != null)
        {
            BedTransferPopupOverlay.Visibility = Visibility.Collapsed;
        }
    }

    public void ToggleBedTransferPopup()
    {
        if (IsBedTransferPopupOpen)
        {
            CloseBedTransferPopup();
        }
        else
        {
            OpenBedTransferPopup();
        }
    }

    private void OnBedTransferDialogPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private void OnBedTransferPopupBackdropPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, BedTransferPopupOverlay))
        {
            CloseBedTransferPopup();
        }
    }

    public bool IsPendingTransferWarningPopupOpen => PendingTransferWarningPopupOverlay != null && PendingTransferWarningPopupOverlay.Visibility == Visibility.Visible;

    public void OpenPendingTransferWarningPopup(string title = "Cancel Pending Transfer", string? message = null)
    {
        if (PendingTransferWarningPopupOverlay != null)
        {
            PendingTransferWarningPopupControl?.SetDialogMode(title, message);
            PendingTransferWarningPopupOverlay.Visibility = Visibility.Visible;
            AnimateViewEntrance(PendingTransferWarningPopupOverlay);
        }
    }

    public void ClosePendingTransferWarningPopup()
    {
        if (PendingTransferWarningPopupOverlay != null)
        {
            PendingTransferWarningPopupOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void OnPendingTransferWarningDialogPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private void OnPendingTransferWarningBackdropPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, PendingTransferWarningPopupOverlay))
        {
            ClosePendingTransferWarningPopup();
        }
    }

    public bool IsViewEncounterPopupOpen => ViewEncounterPopupOverlay != null && ViewEncounterPopupOverlay.Visibility == Visibility.Visible;

    public void OpenViewEncounterPopup(string patientName = "PATIENT ENCOUNTER DEMO")
    {
        if (ViewEncounterPopupOverlay != null)
        {
            ViewEncounterPopupControl?.SetDefaultValues(patientName);
            ViewEncounterPopupOverlay.Visibility = Visibility.Visible;
            AnimateViewEntrance(ViewEncounterPopupOverlay);
        }
    }

    public void CloseViewEncounterPopup()
    {
        if (ViewEncounterPopupOverlay != null)
        {
            ViewEncounterPopupOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void OnViewEncounterDialogPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private void OnViewEncounterBackdropPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, ViewEncounterPopupOverlay))
        {
            CloseViewEncounterPopup();
        }
    }

    public bool IsDeveloperPanelOpen => DeveloperPanelOverlay != null && DeveloperPanelOverlay.Visibility == Visibility.Visible;

    public void OpenDeveloperPanel()
    {
        if (DeveloperPanelOverlay != null)
        {
            DeveloperPanelOverlay.Visibility = Visibility.Visible;
            AnimateViewEntrance(DeveloperPanelOverlay);
        }
    }

    public void CloseDeveloperPanel()
    {
        if (DeveloperPanelOverlay != null)
        {
            DeveloperPanelOverlay.Visibility = Visibility.Collapsed;
        }
    }

    public bool IsCarePathwaysOpen => CarePathwaysOverlay != null && CarePathwaysOverlay.Visibility == Visibility.Visible;

    public void OpenCarePathwaysView()
    {
        if (CarePathwaysOverlay != null)
        {
            CarePathwaysOverlay.Visibility = Visibility.Visible;
            AnimateViewEntrance(CarePathwaysOverlay);
        }
    }

    public void CloseCarePathwaysView()
    {
        if (CarePathwaysOverlay != null)
        {
            CarePathwaysOverlay.Visibility = Visibility.Collapsed;
        }
    }

    public bool IsFileManagerOpen => FileManagerOverlay != null && FileManagerOverlay.Visibility == Visibility.Visible;

    public void OpenFileManagerView()
    {
        if (FileManagerOverlay != null)
        {
            FileManagerViewControl?.SetPatientContext(_currentSelectedPatientName, _currentSelectedMrn, _currentSelectedPatientId);
            FileManagerOverlay.Visibility = Visibility.Visible;
            AnimateViewEntrance(FileManagerOverlay);
        }
    }

    public void CloseFileManagerView()
    {
        if (FileManagerOverlay != null)
        {
            FileManagerOverlay.Visibility = Visibility.Collapsed;
        }
    }

    public bool IsMainLogoutConfirmOpen => MainLogoutConfirmOverlay != null && MainLogoutConfirmOverlay.Visibility == Visibility.Visible;

    public void OpenMainLogoutConfirmDialog()
    {
        if (MainLogoutConfirmOverlay != null)
        {
            MainLogoutConfirmOverlay.Visibility = Visibility.Visible;
            AnimateViewEntrance(MainLogoutConfirmOverlay);
        }
    }

    public void CloseMainLogoutConfirmDialog()
    {
        if (MainLogoutConfirmOverlay != null)
        {
            MainLogoutConfirmOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void OnMainLogoutCancelClicked(object sender, RoutedEventArgs e)
    {
        CloseMainLogoutConfirmDialog();
    }

    private void OnMainLogoutConfirmClicked(object sender, RoutedEventArgs e)
    {
        CloseMainLogoutConfirmDialog();
        PerformLogout();
    }

    private void OnMainLogoutBackdropPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, MainLogoutConfirmOverlay))
        {
            CloseMainLogoutConfirmDialog();
        }
    }

    private void OnMainLogoutDialogContainerPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    public async void PerformLogout()
    {
        try
        {
            var authService = App.Services.GetService<AxioVital.Desktop.Services.IAuthenticationService>();
            if (authService != null)
            {
                await authService.LogoutAsync();
            }
        }
        catch { }

        CloseMainLogoutConfirmDialog();
        CloseDeveloperPanel();
        CloseCarePathwaysView();
        CloseFileManagerView();

        if (this.Frame != null)
        {
            this.Frame.Navigate(typeof(LoginPage));
        }
        else if (App.MainWindowInstance != null)
        {
            App.MainWindowInstance.NavigateTo(typeof(LoginPage));
        }
    }

    private bool _isPageFullScreen = false;

    public bool IsPageFullScreen => _isPageFullScreen;

    private void OnFullScreenPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        TogglePageFullScreen();
    }

    public void EnterPageFullScreen()
    {
        _isPageFullScreen = true;

        if (TopRibbonBarGrid != null) TopRibbonBarGrid.Visibility = Visibility.Collapsed;
        if (SubNavBarGrid != null) SubNavBarGrid.Visibility = Visibility.Collapsed;
        if (CategoryBarGrid != null) CategoryBarGrid.Visibility = Visibility.Collapsed;
        if (DarkHeaderBarGrid != null) DarkHeaderBarGrid.Visibility = Visibility.Collapsed;
        if (TabStripBarGrid != null) TabStripBarGrid.Visibility = Visibility.Collapsed;
        if (PermanentFooterBar != null) PermanentFooterBar.Visibility = Visibility.Collapsed;

        if (App.MainWindowInstance != null && App.MainWindowInstance.AppWindow?.Presenter.Kind != Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen)
        {
            App.MainWindowInstance.EnterFullScreen();
        }
    }

    public void ExitPageFullScreen()
    {
        _isPageFullScreen = false;

        if (TopRibbonBarGrid != null) TopRibbonBarGrid.Visibility = Visibility.Visible;
        if (SubNavBarGrid != null) SubNavBarGrid.Visibility = Visibility.Visible;
        if (CategoryBarGrid != null) CategoryBarGrid.Visibility = Visibility.Visible;
        if (DarkHeaderBarGrid != null) DarkHeaderBarGrid.Visibility = Visibility.Visible;
        if (TabStripBarGrid != null) TabStripBarGrid.Visibility = Visibility.Visible;
        if (PermanentFooterBar != null) PermanentFooterBar.Visibility = Visibility.Visible;

        if (App.MainWindowInstance != null && App.MainWindowInstance.AppWindow?.Presenter.Kind == Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen)
        {
            App.MainWindowInstance.ExitFullScreen();
        }
        UpdateTitleBarRightInset();
    }

    public void TogglePageFullScreen()
    {
        if (_isPageFullScreen)
        {
            ExitPageFullScreen();
        }
        else
        {
            EnterPageFullScreen();
        }
    }

    private void OnPatientActionsMenuButtonClick(object sender, RoutedEventArgs e)
    {
    }


    public void FocusSearchBox()
    {
        try
        {
            if (IsDeveloperPanelOpen) CloseDeveloperPanel();
            if (IsCarePathwaysOpen) CloseCarePathwaysView();
            if (IsFileManagerOpen) CloseFileManagerView();
            if (IsQuickPanelOpen) CloseQuickPanel();
            if (IsPersonSearchOpen) ClosePersonSearch();
            if (IsPatientDetailsPopupOpen) ClosePatientDetailsPopup();
            if (IsPatientMedicationPopupOpen) ClosePatientMedicationPopup();
            if (IsMainLogoutConfirmOpen) CloseMainLogoutConfirmDialog();
            if (BedTransferPopupOverlay != null && BedTransferPopupOverlay.Visibility == Visibility.Visible)
                BedTransferPopupOverlay.Visibility = Visibility.Collapsed;
            if (PendingTransferWarningPopupOverlay != null && PendingTransferWarningPopupOverlay.Visibility == Visibility.Visible)
                PendingTransferWarningPopupOverlay.Visibility = Visibility.Collapsed;
            if (ViewEncounterPopupOverlay != null && ViewEncounterPopupOverlay.Visibility == Visibility.Visible)
                ViewEncounterPopupOverlay.Visibility = Visibility.Collapsed;

            if (_isPageFullScreen)
            {
                ExitPageFullScreen();
            }

            if (DarkHeaderBarGrid != null)
            {
                DarkHeaderBarGrid.Visibility = Visibility.Visible;
            }

            if (SearchBox != null)
            {
                SearchBox.IsEnabled = true;
                SearchBox.Visibility = Visibility.Visible;
                SearchBox.Focus(FocusState.Keyboard);
                if (!string.IsNullOrEmpty(SearchBox.Text))
                {
                    SearchBox.SelectAll();
                }
                else
                {
                    SearchBox.SelectionStart = 0;
                    SearchBox.SelectionLength = 0;
                }

                this.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
                {
                    if (SearchBox != null)
                    {
                        SearchBox.Focus(FocusState.Keyboard);
                        if (string.IsNullOrEmpty(SearchBox.Text))
                        {
                            SearchBox.SelectionStart = 0;
                            SearchBox.SelectionLength = 0;
                        }
                        else
                        {
                            SearchBox.SelectAll();
                        }
                    }
                });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"FocusSearchBox error: {ex.Message}");
        }
    }

    private void OnSearchBoxGotFocus(object sender, RoutedEventArgs e)
    {
        if (SearchBarContainerBorder != null)
        {
            SearchBarContainerBorder.BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 66, 197, 244));
            SearchBarContainerBorder.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 48, 77));
            SearchBarContainerBorder.BorderThickness = new Thickness(1.5);
        }
    }

    private void OnSearchBoxLostFocus(object sender, RoutedEventArgs e)
    {
        if (SearchBarContainerBorder != null)
        {
            SearchBarContainerBorder.BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 13, 59, 92));
            SearchBarContainerBorder.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 6, 39, 64));
            SearchBarContainerBorder.BorderThickness = new Thickness(1);
        }
    }

    private void OnSearchBarBorderPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        FocusSearchBox();
    }

    private void OnSearchBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (SearchPlaceholderText != null && sender is TextBox tb)
        {
            SearchPlaceholderText.Visibility = string.IsNullOrEmpty(tb.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    public bool IsPatientMedicationPopupOpen => 
        MedicationListPopupOverlay != null && MedicationListPopupOverlay.Visibility == Visibility.Visible;

    public void OpenMedicationListPopup()
    {
        if (MedicationListPopupOverlay != null)
        {
            MedicationListPopupOverlay.Visibility = Visibility.Visible;
            AnimateViewEntrance(MedicationListPopupOverlay);
        }
    }

    public void ClosePatientMedicationPopup()
    {
        CloseMedicationListPopup();
    }

    public void CloseMedicationListPopup()
    {
        if (MedicationListPopupOverlay != null)
        {
            MedicationListPopupOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void OnMedicationPopupBackdropPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, MedicationListPopupOverlay))
        {
            CloseMedicationListPopup();
        }
    }

    private void OnMedicationPopupDialogPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private void OnMedicationPopupCloseRequested(object? sender, EventArgs e)
    {
        CloseMedicationListPopup();
    }

    private void OnMedicationPopupReconcileCompleted(object? sender, EventArgs e)
    {
        CloseMedicationListPopup();
    }

    public bool IsQuickPanelOpen => QuickPanelOverlay != null && QuickPanelOverlay.Visibility == Visibility.Visible;

    public void CloseQuickPanel()
    {
        if (QuickPanelOverlay != null)
        {
            QuickPanelOverlay.Visibility = Visibility.Collapsed;
        }
    }

    public void ToggleQuickPanel()
    {
        if (QuickPanelOverlay != null)
        {
            if (QuickPanelOverlay.Visibility == Visibility.Visible)
            {
                QuickPanelOverlay.Visibility = Visibility.Collapsed;
            }
            else
            {
                QuickPanelOverlay.Visibility = Visibility.Visible;
                AnimateViewEntrance(QuickPanelOverlay);
            }
        }
    }


    private void OnQuickPanelBackdropPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, QuickPanelOverlay))
        {
            CloseQuickPanel();
        }
    }

    private void OnQuickPanelDialogPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private void OnQuickPanelCancelClick(object sender, RoutedEventArgs e)
    {
        if (QuickPanelOverlay != null)
        {
            QuickPanelOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void OnQuickPanelOkClick(object sender, RoutedEventArgs e)
    {
        if (QuickPanelItemsGridView?.SelectedItem is GridViewItem selectedItem && selectedItem.Tag is string actionTag)
        {
            ExecuteQuickPanelAction(actionTag);
        }
        else
        {
            if (QuickPanelOverlay != null)
            {
                QuickPanelOverlay.Visibility = Visibility.Collapsed;
            }
        }
    }

    private void OnQuickPanelItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is GridViewItem item && item.Tag is string actionTag)
        {
            ExecuteQuickPanelAction(actionTag);
        }
    }

    private void ExecuteQuickPanelAction(string actionTag)
    {
        if (QuickPanelOverlay != null)
        {
            QuickPanelOverlay.Visibility = Visibility.Collapsed;
        }

        switch (actionTag)
        {
            case "facility_transfer":
                OpenPendingTransferWarningPopup("Facility Transfer");
                break;
            case "cancel_pending_transfer":
            case "cancel_transfer":
                OpenPendingTransferWarningPopup("Cancel Pending Transfer");
                break;
            case "view_encounter":
                OpenViewEncounterPopup("PATIENT ENCOUNTER DEMO");
                break;
            case "add_person":
            case "view_person":
                ShowPatientProfileView();
                break;
            case "bed_transfer":
                OpenBedTransferPopup();
                break;
            case "pending_transfer":
                OpenPendingTransferWarningPopup("Pending Transfer");
                break;
            default:
                break;
        }
    }

    private void OnDropdownItemPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 238, 242, 246));
        }
    }

    private void OnDropdownItemPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
    }

    private void OnPatientActionDropdownItemPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b && b.Tag is string actionTag)
        {
            if (PatientActionsFlyout != null)
            {
                PatientActionsFlyout.Hide();
            }
            else if (PatientActionsMenuButton?.Flyout != null)
            {
                PatientActionsMenuButton.Flyout.Hide();
            }

            ExecuteQuickPanelAction(actionTag);
        }
    }

    private void OnTopRibbonHelpFlyoutOpened(object sender, object e)
    {
        if (TopRibbonHelpButton != null)
        {
            TopRibbonHelpButton.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 212, 232, 245));
        }
        if (TopRibbonHelpText != null)
        {
            TopRibbonHelpText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 37, 64));
        }

        if (EditorPlaygroundSubFlyout != null && EditorPlaygroundSubFlyout.IsOpen)
        {
            EditorPlaygroundSubFlyout.Hide();
        }

        if (HelpEditorPlaygroundRow != null)
        {
            HelpEditorPlaygroundRow.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
        if (HelpEditorPlaygroundText != null)
        {
            HelpEditorPlaygroundText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59));
        }
        if (HelpEditorPlaygroundIcon != null)
        {
            HelpEditorPlaygroundIcon.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139));
        }
    }

    private void OnTopRibbonHelpFlyoutClosed(object sender, object e)
    {
        if (TopRibbonHelpButton != null)
        {
            TopRibbonHelpButton.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
        if (TopRibbonHelpText != null)
        {
            TopRibbonHelpText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 51, 51));
        }
    }

    private void OnHelpItemPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 6, 72, 117));
            if (b.Child is TextBlock tb)
            {
                tb.Foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
            }
            else if (b.Child is Grid g)
            {
                foreach (var child in g.Children)
                {
                    if (child is TextBlock gtb) gtb.Foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
                    if (child is FontIcon fi) fi.Foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
                }
            }

            // If entering main column item other than playground, close subflyout
            if (b.Tag is string tag && (tag == "help_welcome" || tag == "help_commands" || tag == "help_walkthrough" || 
                tag == "help_feedback" || tag == "help_diagnostics" || tag == "help_license" || tag == "help_devtools" || 
                tag == "help_process_explorer" || tag == "help_updates" || tag == "help_about"))
            {
                if (EditorPlaygroundSubFlyout != null && EditorPlaygroundSubFlyout.IsOpen)
                {
                    EditorPlaygroundSubFlyout.Hide();
                }
                if (HelpEditorPlaygroundRow != null)
                {
                    HelpEditorPlaygroundRow.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
                }
                if (HelpEditorPlaygroundText != null)
                {
                    HelpEditorPlaygroundText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59));
                }
                if (HelpEditorPlaygroundIcon != null)
                {
                    HelpEditorPlaygroundIcon.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139));
                }
            }
        }
    }

    private void OnHelpItemPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            // If it's the highlighted active item "Open View...", keep its distinct state
            if (b.Tag is string tag && tag == "help_open_view")
            {
                b.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 101, 142));
                if (b.Child is TextBlock otb) otb.Foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
                return;
            }

            b.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            if (b.Child is TextBlock tb)
            {
                tb.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59));
            }
            else if (b.Child is Grid g)
            {
                if (g.Children.Count > 0 && g.Children[0] is TextBlock tb1)
                {
                    tb1.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59));
                }
                if (g.Children.Count > 1)
                {
                    if (g.Children[1] is TextBlock tb2) tb2.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139));
                    if (g.Children[1] is FontIcon fi) fi.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139));
                }
            }
        }
    }

    private void OnEditorPlaygroundPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        OpenEditorPlaygroundSubmenu();
    }

    private void OnEditorPlaygroundPointerExited(object sender, PointerRoutedEventArgs e)
    {
        // Keep active row state while submenu is visible
    }

    private void OnEditorPlaygroundMenuButtonClick(object sender, RoutedEventArgs e)
    {
        OpenEditorPlaygroundSubmenu();
    }

    private void OpenEditorPlaygroundSubmenu()
    {
        if (HelpEditorPlaygroundRow != null)
        {
            HelpEditorPlaygroundRow.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 6, 72, 117));
        }
        if (HelpEditorPlaygroundText != null)
        {
            HelpEditorPlaygroundText.Foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
        }
        if (HelpEditorPlaygroundIcon != null)
        {
            HelpEditorPlaygroundIcon.Foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
        }

        if (EditorPlaygroundSubFlyout != null && EditorPlaygroundMenuButton != null)
        {
            EditorPlaygroundSubFlyout.ShowAt(EditorPlaygroundMenuButton);
        }
    }

    private void OnHelpCustomItemPressed(object sender, PointerRoutedEventArgs e)
    {
        if (EditorPlaygroundSubFlyout != null && EditorPlaygroundSubFlyout.IsOpen)
        {
            EditorPlaygroundSubFlyout.Hide();
        }

        if (TopRibbonHelpButton?.Flyout != null)
        {
            TopRibbonHelpButton.Flyout.Hide();
        }

        if (sender is Border b && b.Tag is string tag)
        {
            switch (tag)
            {
                case "help_welcome":
                case "help_walkthrough":
                    ShowPatientProfileView();
                    break;
                case "help_commands":
                case "help_cmd_palette":
                case "help_search":
                    FocusSearchBox();
                    break;
                case "help_open_view":
                case "help_explorer":
                    ShowPatientListView();
                    break;
                case "help_devtools":
                    OpenDeveloperPanel();
                    break;
                default:
                    if (PermanentFooterPatientText != null)
                    {
                        PermanentFooterPatientText.Text = $"AxioVital Help: Action executed ({tag})";
                    }
                    break;
            }
        }
    }

    // ==================== TASK / EDIT / VIEW / INBOX RIBBON HANDLERS ====================

    private void OnInboxButtonClick(object sender, RoutedEventArgs e)
    {
        ShowMessageCenterView();
    }

    private void OnTopRibbonTaskFlyoutOpened(object sender, object e)
    {
        if (TopRibbonTaskButton != null)
        {
            TopRibbonTaskButton.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 212, 232, 245));
            TopRibbonTaskButton.BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 160, 196, 232));
        }
        if (TopRibbonTaskText != null)
        {
            TopRibbonTaskText.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
            TopRibbonTaskText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 37, 64));
        }
    }

    private void OnTopRibbonTaskFlyoutClosed(object sender, object e)
    {
        if (TopRibbonTaskButton != null)
        {
            TopRibbonTaskButton.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            TopRibbonTaskButton.BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
        if (TopRibbonTaskText != null)
        {
            TopRibbonTaskText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
            TopRibbonTaskText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 51, 51));
        }
    }

    private void OnTaskMenuItemPressed(object sender, PointerRoutedEventArgs e)
    {
        if (TopRibbonTaskButton?.Flyout != null)
        {
            TopRibbonTaskButton.Flyout.Hide();
        }
        if (sender is Border b && b.Tag is string tag)
        {
            switch (tag)
            {
                case "task_new_patient":
                    OpenPatientDetailsPopupForNew();
                    break;
                case "task_patient_search":
                    TogglePersonSearch();
                    break;
                case "task_quick_panel":
                    ToggleQuickPanel();
                    break;
                case "task_print":
                    break;
                case "task_lock":
                case "task_exit":
                    OpenMainLogoutConfirmDialog();
                    break;
            }
        }
    }

    private void OnTopRibbonEditFlyoutOpened(object sender, object e)
    {
        if (TopRibbonEditButton != null)
        {
            TopRibbonEditButton.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 212, 232, 245));
            TopRibbonEditButton.BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 160, 196, 232));
        }
        if (TopRibbonEditText != null)
        {
            TopRibbonEditText.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
            TopRibbonEditText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 37, 64));
        }
    }

    private void OnTopRibbonEditFlyoutClosed(object sender, object e)
    {
        if (TopRibbonEditButton != null)
        {
            TopRibbonEditButton.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            TopRibbonEditButton.BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
        if (TopRibbonEditText != null)
        {
            TopRibbonEditText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
            TopRibbonEditText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 51, 51));
        }
    }

    private void OnEditMenuItemPressed(object sender, PointerRoutedEventArgs e)
    {
        if (TopRibbonEditButton?.Flyout != null)
        {
            TopRibbonEditButton.Flyout.Hide();
        }
    }

    private void OnTopRibbonViewFlyoutOpened(object sender, object e)
    {
        if (TopRibbonViewButton != null)
        {
            TopRibbonViewButton.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 212, 232, 245));
            TopRibbonViewButton.BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 160, 196, 232));
        }
        if (TopRibbonViewText != null)
        {
            TopRibbonViewText.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
            TopRibbonViewText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 37, 64));
        }
    }

    private void OnTopRibbonViewFlyoutClosed(object sender, object e)
    {
        if (TopRibbonViewButton != null)
        {
            TopRibbonViewButton.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            TopRibbonViewButton.BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
        if (TopRibbonViewText != null)
        {
            TopRibbonViewText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
            TopRibbonViewText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 51, 51));
        }
    }

    private void OnViewMenuItemPressed(object sender, PointerRoutedEventArgs e)
    {
        if (TopRibbonViewButton?.Flyout != null)
        {
            TopRibbonViewButton.Flyout.Hide();
        }
        if (sender is Border b && b.Tag is string tag)
        {
            switch (tag)
            {
                case "view_fullscreen":
                    TogglePageFullScreen();
                    break;
                case "view_refresh":
                    ShowPatientProfileByName(_currentSelectedPatientName);
                    break;
                case "view_quick_panel":
                    ToggleQuickPanel();
                    break;
                case "view_developer_panel":
                    ToggleDeveloperPanel();
                    break;
                case "view_file_manager":
                    OpenFileManagerView();
                    break;
            }
        }
    }

    private void OnMenuItemPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 12, 74, 112));
            if (b.Child is TextBlock tb)
            {
                tb.Foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
            }
            else if (b.Child is Grid g)
            {
                foreach (var child in g.Children)
                {
                    if (child is TextBlock gtb)
                    {
                        gtb.Foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
                    }
                }
            }
        }
    }

    private void OnMenuItemPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            if (b.Child is TextBlock tb)
            {
                tb.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59));
            }
            else if (b.Child is Grid g)
            {
                for (int i = 0; i < g.Children.Count; i++)
                {
                    if (g.Children[i] is TextBlock gtb)
                    {
                        gtb.Foreground = i == 0 ? new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59)) : new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139));
                    }
                }
            }
        }
    }

    private void OnTopRibbonAmbulatoryFlyoutOpened(object sender, object e)
    {
        if (TopRibbonAmbulatoryButton != null)
        {
            TopRibbonAmbulatoryButton.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 212, 232, 245));
            TopRibbonAmbulatoryButton.BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 160, 196, 232));
        }
        if (TopRibbonAmbulatoryText != null)
        {
            TopRibbonAmbulatoryText.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
            TopRibbonAmbulatoryText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 37, 64));
        }
    }

    private void OnTopRibbonAmbulatoryFlyoutClosed(object sender, object e)
    {
        if (TopRibbonAmbulatoryButton != null)
        {
            TopRibbonAmbulatoryButton.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            TopRibbonAmbulatoryButton.BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
        if (TopRibbonAmbulatoryText != null)
        {
            TopRibbonAmbulatoryText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
            TopRibbonAmbulatoryText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 51, 51));
        }
    }

    private void OnAmbulatoryItemPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 12, 74, 112));
            if (b.Child is TextBlock tb)
            {
                tb.Foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
            }
        }
    }

    private void OnAmbulatoryItemPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            if (b.Child is TextBlock tb)
            {
                tb.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59));
            }
        }
    }

    private void OnAmbulatoryCustomItemPressed(object sender, PointerRoutedEventArgs e)
    {
        if (TopRibbonAmbulatoryButton?.Flyout != null)
        {
            TopRibbonAmbulatoryButton.Flyout.Hide();
        }

        if (sender is Border b && b.Tag is string tag)
        {
            ExecuteAmbulatoryDropdownAction(tag);
        }
    }

    private void ExecuteAmbulatoryDropdownAction(string tag)
    {
        switch (tag)
        {
            case "amb_appointment_request":
                ShowSchedulerView();
                break;
            case "amb_referrals_transfer":
                ShowReferralsTransferListView();
                break;
            case "amb_discharge_list":
                ShowDischargeListView();
                break;
            default:
                break;
        }
    }

    private void OnTopRibbonClinicalFlyoutOpened(object sender, object e)
    {
        if (TopRibbonClinicalButton != null)
        {
            TopRibbonClinicalButton.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 254, 240, 138));
            TopRibbonClinicalButton.BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 234, 179, 8));
        }
        if (TopRibbonClinicalText != null)
        {
            TopRibbonClinicalText.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
            TopRibbonClinicalText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 37, 64));
        }
    }

    private void OnTopRibbonClinicalFlyoutClosed(object sender, object e)
    {
        if (TopRibbonClinicalButton != null)
        {
            TopRibbonClinicalButton.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            TopRibbonClinicalButton.BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
        if (TopRibbonClinicalText != null)
        {
            TopRibbonClinicalText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
            TopRibbonClinicalText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 51, 51));
        }
    }

    private void OnClinicalItemPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 12, 74, 112));
            if (b.Child is TextBlock tb)
            {
                tb.Foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
            }
        }
    }

    private void OnClinicalItemPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            if (b.Tag as string == "clin_mtuitive_edge")
            {
                b.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 254, 240, 138));
                if (b.Child is TextBlock tb)
                {
                    tb.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59));
                }
            }
            else
            {
                b.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
                if (b.Child is TextBlock tb)
                {
                    tb.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59));
                }
            }
        }
    }

    private void OnClinicalCustomItemPressed(object sender, PointerRoutedEventArgs e)
    {
        if (TopRibbonClinicalButton?.Flyout != null)
        {
            TopRibbonClinicalButton.Flyout.Hide();
        }

        if (sender is Border b && b.Tag is string tag)
        {
            ExecuteClinicalDropdownAction(tag);
        }
    }

    private void ExecuteClinicalDropdownAction(string tag)
    {
        switch (tag)
        {
            case "clin_provider_view":
                ShowPatientProfileView();
                break;
            case "clin_results_review":
                ShowLabsView();
                break;
            case "clin_orders":
                ShowOrdersView();
                break;
            case "clin_documentation":
                ShowPatientProfileView();
                PatientProfileViewControl?.SelectSection("documentation");
                break;
            case "clin_outside_records":
                ShowPatientProfileView();
                PatientProfileViewControl?.SelectSection("outside_records");
                break;
            case "clin_allergies":
                ShowPatientProfileView();
                PatientProfileViewControl?.SelectSection("allergies");
                break;
            case "clin_clinical_media":
                ShowPatientProfileView();
                PatientProfileViewControl?.SelectSection("clinical_media");
                break;
            case "clin_diagnoses":
                ShowPatientProfileView();
                PatientProfileViewControl?.SelectSection("diagnoses");
                break;
            case "clin_form_browser":
                ShowPatientProfileView();
                PatientProfileViewControl?.SelectSection("form_browser");
                break;
            case "clin_growth_chart":
                ShowGrowthChartView();
                break;
            case "clin_histories":
                ShowHistoriesChartView();
                break;
            case "clin_interactive_view":
                ShowPatientProfileView();
                PatientProfileViewControl?.SelectSection("interactive_view");
                break;
            case "clin_mar_summary":
                ShowPatientProfileView();
                PatientProfileViewControl?.SelectSection("mar_summary");
                break;
            case "clin_medication_list":
                ShowPatientProfileView();
                PatientProfileViewControl?.SelectSection("medication_list");
                break;
            case "clin_patient_info":
                ShowPatientProfileView();
                PatientProfileViewControl?.SelectSection("patient_info");
                break;
            case "clin_recommendations":
                ShowQualityMeasuresView();
                break;
            case "clin_smart_app_validator":
                ShowCareWorkflowView();
                break;
            case "clin_axionote_note":
            case "clin_axionote_edge":
            case "clin_axionote_enterprise":
            case "clin_workflowview_edge":
            case "clin_axionote_dev":
            case "clin_axionote_debug":
            case "clin_mtuitive_ie":
            case "clin_mtuitive_edge":
            case "clin_opnote_prod":
            case "clin_mtuitive_dev":
            case "clin_opnote_debug":
                ShowCareWorkflowView();
                break;
            case "clin_patient_pharmacy":
                ShowPatientProfileView();
                PatientProfileViewControl?.SelectSection("medication_list");
                break;
            case "clin_chart_accessed_by":
                break;
            case "clin_close_charts":
                ShowMessageCenterView();
                break;
            case "clin_calculator":
                ShowAnalyticsView();
                break;
            case "clin_adhoc_charting":
                ShowOngoingActivitiesView();
                break;
            case "clin_view_charges":
                ShowDashboardView();
                break;
            default:
                ShowPatientProfileView();
                break;
        }

        if (PermanentFooterPatientText != null)
        {
            PermanentFooterPatientText.Text = $"AxioVital Clinical: Active Module ({tag})";
        }
    }

    public bool IsPersonSearchOpen => PersonSearchOverlay != null && PersonSearchOverlay.Visibility == Visibility.Visible;

    public void ClosePersonSearch()
    {
        if (PersonSearchOverlay != null)
        {
            PersonSearchOverlay.Visibility = Visibility.Collapsed;
        }
        if (PersonSearchMinimizedBar != null)
        {
            PersonSearchMinimizedBar.Visibility = Visibility.Collapsed;
        }
    }

    public void OpenPersonSearch()
    {
        if (PersonSearchOverlay != null)
        {
            PersonSearchOverlay.Visibility = Visibility.Visible;
            if (PersonSearchDialogContainer != null)
            {
                PersonSearchDialogContainer.Visibility = Visibility.Visible;
                AnimateViewEntrance(PersonSearchDialogContainer);
            }
            if (PersonSearchMinimizedBar != null)
            {
                PersonSearchMinimizedBar.Visibility = Visibility.Collapsed;
            }
            EnsurePersonDatabaseInitialized();
            PerformPersonSearch();
            PersonSearchLastNameBox?.Focus(FocusState.Programmatic);
        }
    }

    public void TogglePersonSearch()
    {
        if (IsPersonSearchOpen && (PersonSearchDialogContainer?.Visibility == Visibility.Visible))
        {
            ClosePersonSearch();
        }
        else
        {
            OpenPersonSearch();
        }
    }

    private bool _isPersonSearchMaximized = false;

    private void OnPersonSearchMinimizeClick(object sender, PointerRoutedEventArgs e)
    {
        if (PersonSearchDialogContainer != null && PersonSearchMinimizedBar != null)
        {
            PersonSearchDialogContainer.Visibility = Visibility.Collapsed;
            PersonSearchMinimizedBar.Visibility = Visibility.Visible;
            AnimateViewEntrance(PersonSearchMinimizedBar);
        }
    }

    private void OnPersonSearchRestoreFromMinClick(object sender, PointerRoutedEventArgs e)
    {
        if (PersonSearchDialogContainer != null && PersonSearchMinimizedBar != null)
        {
            PersonSearchMinimizedBar.Visibility = Visibility.Collapsed;
            PersonSearchDialogContainer.Visibility = Visibility.Visible;
            AnimateViewEntrance(PersonSearchDialogContainer);
        }
    }

    private void OnPersonSearchMaximizeToggleClick(object sender, PointerRoutedEventArgs e)
    {
        if (PersonSearchDialogContainer == null) return;

        _isPersonSearchMaximized = !_isPersonSearchMaximized;

        if (_isPersonSearchMaximized)
        {
            PersonSearchDialogContainer.Width = double.NaN;
            PersonSearchDialogContainer.Height = double.NaN;
            PersonSearchDialogContainer.Margin = new Thickness(14, 14, 14, 14);
            PersonSearchDialogContainer.HorizontalAlignment = HorizontalAlignment.Stretch;
            PersonSearchDialogContainer.VerticalAlignment = VerticalAlignment.Stretch;
            if (PersonSearchMaximizeIcon != null) PersonSearchMaximizeIcon.Text = "🗗";
        }
        else
        {
            PersonSearchDialogContainer.Width = 980;
            PersonSearchDialogContainer.Height = 600;
            PersonSearchDialogContainer.Margin = new Thickness(0);
            PersonSearchDialogContainer.HorizontalAlignment = HorizontalAlignment.Center;
            PersonSearchDialogContainer.VerticalAlignment = VerticalAlignment.Center;
            if (PersonSearchMaximizeIcon != null) PersonSearchMaximizeIcon.Text = "🗖";
        }
    }

    private void OnNoticeBannerExpandPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (NoticeBannerExpandedDetails != null)
        {
            if (NoticeBannerExpandedDetails.Visibility == Visibility.Visible)
            {
                NoticeBannerExpandedDetails.Visibility = Visibility.Collapsed;
                if (NoticeBannerExpandIcon != null) NoticeBannerExpandIcon.Glyph = "\uE740";
            }
            else
            {
                NoticeBannerExpandedDetails.Visibility = Visibility.Visible;
                if (NoticeBannerExpandIcon != null) NoticeBannerExpandIcon.Glyph = "\uE70E";
            }
        }
    }

    private void OnTitleBarButtonPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border border)
        {
            border.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(60, 255, 255, 255));
        }
    }

    private void OnTitleBarButtonPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border border)
        {
            border.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
    }

    private void OnCloseButtonPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border border)
        {
            border.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 239, 68, 68));
        }
    }

    private void OnCloseButtonPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border border)
        {
            border.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
    }

    private void OnPersonSearchBackdropPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, PersonSearchOverlay))
        {
            return;
        }
        if (PersonSearchMinimizedBar?.Visibility == Visibility.Visible)
        {
            return;
        }
        ClosePersonSearch();
    }

    private void OnPersonSearchDialogPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private void OnPersonSearchCancelClick(object sender, RoutedEventArgs e)
    {
        ClosePersonSearch();
    }

    private void OnPersonSearchCancelClick(object sender, PointerRoutedEventArgs e)
    {
        ClosePersonSearch();
    }

    private void OnPersonSearchClearClick(object sender, RoutedEventArgs e)
    {
        if (PersonSearchLastNameBox != null) PersonSearchLastNameBox.Text = string.Empty;
        if (PersonSearchFirstNameBox != null) PersonSearchFirstNameBox.Text = string.Empty;
        if (PersonSearchDobBox != null) PersonSearchDobBox.Text = string.Empty;
        if (PersonSearchPhoneBox != null) PersonSearchPhoneBox.Text = string.Empty;
        if (PersonSearchEncounterBox != null) PersonSearchEncounterBox.Text = string.Empty;

        PerformPersonSearch();
    }

    private void OnPersonSearchButtonClick(object sender, RoutedEventArgs e)
    {
        PerformPersonSearch();
    }

    private void OnPersonSearchBoxKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            PerformPersonSearch();
            e.Handled = true;
        }
    }

    private void OnLinkBorderPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border border)
        {
            border.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 241, 245, 249));
        }
    }

    private void OnLinkBorderPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border border)
        {
            border.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
    }

    public class PersonSearchRecord
    {
        public string Name { get; set; } = string.Empty;
        public string Mrn { get; set; } = string.Empty;
        public string Dob { get; set; } = string.Empty;
        public string Sex { get; set; } = string.Empty;
        public string Age { get; set; } = string.Empty;
        public string AccountNumber { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public PatientDto? PatientDtoRef { get; set; }
        public List<EncounterSearchRecord> Encounters { get; set; } = new();
    }

    public class EncounterSearchRecord
    {
        public string EncounterNumber { get; set; } = string.Empty;
        public string Facility { get; set; } = string.Empty;
        public string EncounterType { get; set; } = string.Empty;
        public string DateOfService { get; set; } = string.Empty;
        public string Resource { get; set; } = string.Empty;
        public string Guarantor { get; set; } = string.Empty;
        public string DischargeDate { get; set; } = string.Empty;
    }

    private List<PersonSearchRecord>? _globalPersonDatabase;
    private PersonSearchRecord? _selectedPersonRecord;
    private Border? _selectedPersonRowBorder;

    private void EnsurePersonDatabaseInitialized()
    {
        if (_globalPersonDatabase != null) return;

        _globalPersonDatabase = new List<PersonSearchRecord>
        {
            new PersonSearchRecord
            {
                Name = "AXIO, MOCK",
                Mrn = "1000245689",
                Dob = "08/08/96",
                Sex = "M",
                Age = "30",
                AccountNumber = "98214567",
                Address = "123 Medical Center Way, Vancouver, BC",
                Phone = "09243657795",
                Encounters = new List<EncounterSearchRecord>
                {
                    new() { EncounterNumber = "ENC-849201", Facility = "Axio General Hospital", EncounterType = "Inpatient", DateOfService = "08/12/2026", Resource = "Dr. Robert Chen", Guarantor = "Self", DischargeDate = "--" },
                    new() { EncounterNumber = "ENC-830112", Facility = "Axio West Clinic", EncounterType = "Outpatient", DateOfService = "05/10/2026", Resource = "Dr. Sarah Jenkins", Guarantor = "BlueCross", DischargeDate = "05/10/2026" }
                }
            },
            new PersonSearchRecord
            {
                Name = "JOHN DOE",
                Mrn = "1000245690",
                Dob = "05/14/81",
                Sex = "M",
                Age = "45",
                AccountNumber = "98214568",
                Address = "742 Evergreen Terrace, Seattle, WA",
                Phone = "555-0199",
                Encounters = new List<EncounterSearchRecord>
                {
                    new() { EncounterNumber = "ENC-849202", Facility = "Axio Medical Center", EncounterType = "Outpatient", DateOfService = "08/20/2026", Resource = "Dr. Sarah Jenkins", Guarantor = "BlueCross", DischargeDate = "--" }
                }
            },
            new PersonSearchRecord
            {
                Name = "TEST, NEWMERGE ONE",
                Mrn = "64802090",
                Dob = "01/01/51",
                Sex = "F",
                Age = "75",
                AccountNumber = "98214569",
                Address = "456 Elm St, Portland, OR",
                Phone = "555-0144",
                Encounters = new List<EncounterSearchRecord>
                {
                    new() { EncounterNumber = "ENC-648021", Facility = "Axio Community Clinic", EncounterType = "Ambulatory", DateOfService = "07/15/2026", Resource = "Dr. Alan Grant", Guarantor = "Medicare", DischargeDate = "07/15/2026" }
                }
            },
            new PersonSearchRecord
            {
                Name = "PHARMDRC, EIGHTMONTH",
                Mrn = "64802042",
                Dob = "09/22/16",
                Sex = "M",
                Age = "9",
                AccountNumber = "98214570",
                Address = "789 Oak Ave, Bellevue, WA",
                Phone = "555-0177",
                Encounters = new List<EncounterSearchRecord>
                {
                    new() { EncounterNumber = "ENC-648022", Facility = "Axio Pediatric Center", EncounterType = "Emergency", DateOfService = "06/10/2026", Resource = "Dr. Emily Stone", Guarantor = "Medicaid", DischargeDate = "06/11/2026" }
                }
            },
            new PersonSearchRecord
            {
                Name = "UCTEST, CPABBLINGCOMB",
                Mrn = "64801201",
                Dob = "03/15/74",
                Sex = "F",
                Age = "52",
                AccountNumber = "98214571",
                Address = "321 Pine Rd, Tacoma, WA",
                Phone = "555-0188",
                Encounters = new List<EncounterSearchRecord>
                {
                    new() { EncounterNumber = "ENC-648023", Facility = "Axio Urgent Care", EncounterType = "Urgent Care", DateOfService = "05/29/2026", Resource = "Dr. James Wilson", Guarantor = "Aetna", DischargeDate = "05/29/2026" }
                }
            },
            new PersonSearchRecord
            {
                Name = "PHARMDRC, EIGHTYEAR",
                Mrn = "64802043",
                Dob = "04/18/83",
                Sex = "F",
                Age = "43",
                AccountNumber = "98214572",
                Address = "654 Maple Dr, Spokane, WA",
                Phone = "555-0122",
                Encounters = new List<EncounterSearchRecord>
                {
                    new() { EncounterNumber = "ENC-648024", Facility = "Axio Medical Center", EncounterType = "Inpatient", DateOfService = "04/05/2026", Resource = "Dr. Marcus Brody", Guarantor = "UnitedHealth", DischargeDate = "04/12/2026" }
                }
            },
            new PersonSearchRecord
            {
                Name = "TESTRODNEY, INPATIENT",
                Mrn = "64802647",
                Dob = "11/14/79",
                Sex = "F",
                Age = "46",
                AccountNumber = "98214573",
                Address = "987 Cedar Blvd, Everett, WA",
                Phone = "555-0166",
                Encounters = new List<EncounterSearchRecord>
                {
                    new() { EncounterNumber = "ENC-648025", Facility = "Axio General Hospital", EncounterType = "Inpatient", DateOfService = "08/01/2026", Resource = "Dr. Lisa Cuddy", Guarantor = "Cigna", DischargeDate = "--" }
                }
            },
            new PersonSearchRecord
            {
                Name = "MEDTEST, JR",
                Mrn = "64801006",
                Dob = "12/01/87",
                Sex = "M",
                Age = "38",
                AccountNumber = "98214574",
                Address = "159 Birch Ln, Redmond, WA",
                Phone = "555-0133",
                Encounters = new List<EncounterSearchRecord>
                {
                    new() { EncounterNumber = "ENC-648026", Facility = "Axio Specialty Clinic", EncounterType = "Cardiology", DateOfService = "08/18/2026", Resource = "Dr. Gregory House", Guarantor = "Kaiser", DischargeDate = "--" }
                }
            }
        };
    }

    private async void PerformPersonSearch()
    {
        if (PersonSearchResultsPanel == null) return;

        string last = PersonSearchLastNameBox?.Text?.Trim() ?? string.Empty;
        string first = PersonSearchFirstNameBox?.Text?.Trim() ?? string.Empty;
        string dob = PersonSearchDobBox?.Text?.Trim() ?? string.Empty;
        string phone = PersonSearchPhoneBox?.Text?.Trim() ?? string.Empty;
        string enc = PersonSearchEncounterBox?.Text?.Trim() ?? string.Empty;

        string searchTerm = !string.IsNullOrEmpty(last) ? last : (!string.IsNullOrEmpty(first) ? first : string.Empty);

        var results = new List<PersonSearchRecord>();

        // Query real patients from backend API
        try
        {
            var patientService = App.Services?.GetService<IPatientClientService>();
            if (patientService != null)
            {
                var apiPatients = await patientService.GetPatientsAsync(search: searchTerm);
                if (apiPatients != null && apiPatients.Count > 0)
                {
                    foreach (var p in apiPatients)
                    {
                        if (!string.IsNullOrEmpty(last) && !p.LastName.Contains(last, StringComparison.OrdinalIgnoreCase)) continue;
                        if (!string.IsNullOrEmpty(first) && !p.FirstName.Contains(first, StringComparison.OrdinalIgnoreCase)) continue;
                        if (!string.IsNullOrEmpty(phone) && !p.PhoneNumber.Contains(phone, StringComparison.OrdinalIgnoreCase)) continue;

                        results.Add(new PersonSearchRecord
                        {
                            Name = p.FullName,
                            Mrn = p.MedicalRecordNumber,
                            Dob = p.DateOfBirthFormatted,
                            Sex = p.Gender,
                            Age = CalculateAge(p.DateOfBirth),
                            AccountNumber = p.Id.ToString()[..8].ToUpperInvariant(),
                            Address = $"{p.Address}, {p.City}, {p.State}".Trim().Trim(',').Trim(),
                            Phone = p.PhoneNumber,
                            PatientDtoRef = p,
                            Encounters = new List<EncounterSearchRecord>
                            {
                                new()
                                {
                                    EncounterNumber = $"ENC-{p.Id.ToString()[..6].ToUpperInvariant()}",
                                    Facility = "Axio Vital Hospital",
                                    EncounterType = p.Status,
                                    DateOfService = p.CreatedAtFormatted,
                                    Resource = p.AttendingPhysician ?? "Dr. Alex Vance",
                                    Guarantor = p.InsuranceProvider ?? "Self",
                                    DischargeDate = "--"
                                }
                            }
                        });
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to query patients from backend API: {ex.Message}");
        }

        // If no results from backend or offline, check local mock fixtures
        if (results.Count == 0)
        {
            EnsurePersonDatabaseInitialized();
            if (_globalPersonDatabase != null)
            {
                var mockMatches = _globalPersonDatabase.Where(p =>
                {
                    if (!string.IsNullOrEmpty(last) && !p.Name.Contains(last, StringComparison.OrdinalIgnoreCase)) return false;
                    if (!string.IsNullOrEmpty(first) && !p.Name.Contains(first, StringComparison.OrdinalIgnoreCase)) return false;
                    if (!string.IsNullOrEmpty(dob) && !p.Dob.Contains(dob, StringComparison.OrdinalIgnoreCase)) return false;
                    if (!string.IsNullOrEmpty(phone) && !p.Phone.Contains(phone, StringComparison.OrdinalIgnoreCase)) return false;
                    if (!string.IsNullOrEmpty(enc) && !p.Encounters.Any(e => e.EncounterNumber.Contains(enc, StringComparison.OrdinalIgnoreCase))) return false;
                    return true;
                });
                results.AddRange(mockMatches);
            }
        }

        PersonSearchResultsPanel.Children.Clear();
        _selectedPersonRecord = null;
        _selectedPersonRowBorder = null;

        if (EncounterSearchResultsPanel != null)
        {
            EncounterSearchResultsPanel.Children.Clear();
        }
        if (EncounterSearchEmptyPromptText != null)
        {
            EncounterSearchEmptyPromptText.Visibility = Visibility.Visible;
        }
        if (PersonSearchSelectButton != null)
        {
            PersonSearchSelectButton.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240));
            PersonSearchSelectButton.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139));
        }

        if (results.Count == 0)
        {
            if (PersonSearchEmptyPromptText != null)
            {
                PersonSearchEmptyPromptText.Text = "No search results matching the specified criteria.";
                PersonSearchEmptyPromptText.Visibility = Visibility.Visible;
            }
            return;
        }

        if (PersonSearchEmptyPromptText != null)
        {
            PersonSearchEmptyPromptText.Visibility = Visibility.Collapsed;
        }

        int index = 0;
        foreach (var person in results)
        {
            var rowBorder = CreatePersonRow(person, index++);
            PersonSearchResultsPanel.Children.Add(rowBorder);
        }
    }

    private Border CreatePersonRow(PersonSearchRecord person, int index)
    {
        var rowBorder = new Border
        {
            Height = 22,
            Background = new SolidColorBrush(index % 2 == 0 ? Microsoft.UI.ColorHelper.FromArgb(255, 255, 255, 255) : Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
            BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Tag = person
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(35) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var nameBlock = new TextBlock { Text = person.Name, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 101, 142)), FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, FontSize = 10, VerticalAlignment = VerticalAlignment.Center };
        var mrnBlock = new TextBlock { Text = person.Mrn, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center };
        var dobBlock = new TextBlock { Text = person.Dob, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center };
        var sexBlock = new TextBlock { Text = person.Sex, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center };
        var ageBlock = new TextBlock { Text = person.Age, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center };
        var accBlock = new TextBlock { Text = person.AccountNumber, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center };
        var addrBlock = new TextBlock { Text = person.Address, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 71, 85, 105)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };

        var b0 = new Border { Padding = new Thickness(4, 1, 4, 1), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(0, 0, 1, 0), Child = nameBlock };
        var b1 = new Border { Padding = new Thickness(4, 1, 4, 1), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(0, 0, 1, 0), Child = mrnBlock };
        var b2 = new Border { Padding = new Thickness(4, 1, 4, 1), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(0, 0, 1, 0), Child = dobBlock };
        var b3 = new Border { Padding = new Thickness(4, 1, 4, 1), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(0, 0, 1, 0), Child = sexBlock };
        var b4 = new Border { Padding = new Thickness(4, 1, 4, 1), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(0, 0, 1, 0), Child = ageBlock };
        var b5 = new Border { Padding = new Thickness(4, 1, 4, 1), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(0, 0, 1, 0), Child = accBlock };
        var b6 = new Border { Padding = new Thickness(4, 1, 4, 1), Child = addrBlock };

        Grid.SetColumn(b0, 0); Grid.SetColumn(b1, 1); Grid.SetColumn(b2, 2); Grid.SetColumn(b3, 3);
        Grid.SetColumn(b4, 4); Grid.SetColumn(b5, 5); Grid.SetColumn(b6, 6);

        grid.Children.Add(b0); grid.Children.Add(b1); grid.Children.Add(b2); grid.Children.Add(b3);
        grid.Children.Add(b4); grid.Children.Add(b5); grid.Children.Add(b6);

        rowBorder.Child = grid;

        rowBorder.PointerPressed += (s, e) =>
        {
            SelectPersonRecord(person, rowBorder);
        };

        rowBorder.DoubleTapped += (s, e) =>
        {
            SelectPersonRecord(person, rowBorder);
            SelectAndOpenPerson(person);
        };

        return rowBorder;
    }

    private void SelectPersonRecord(PersonSearchRecord person, Border rowBorder)
    {
        if (_selectedPersonRowBorder != null)
        {
            _selectedPersonRowBorder.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 255, 255, 255));
        }

        _selectedPersonRecord = person;
        _selectedPersonRowBorder = rowBorder;
        rowBorder.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 186, 230, 253));

        if (PersonSearchSelectButton != null)
        {
            PersonSearchSelectButton.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 101, 142));
            PersonSearchSelectButton.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 255, 255, 255));
        }

        // Render encounters
        if (EncounterSearchResultsPanel != null)
        {
            EncounterSearchResultsPanel.Children.Clear();

            if (person.Encounters.Count > 0)
            {
                if (EncounterSearchEmptyPromptText != null) EncounterSearchEmptyPromptText.Visibility = Visibility.Collapsed;

                int encIdx = 0;
                foreach (var enc in person.Encounters)
                {
                    var encBorder = new Border
                    {
                        Height = 22,
                        Background = new SolidColorBrush(encIdx % 2 == 0 ? Microsoft.UI.ColorHelper.FromArgb(255, 255, 255, 255) : Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
                        BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)),
                        BorderThickness = new Thickness(0, 0, 0, 1)
                    };

                    var encGrid = new Grid();
                    encGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
                    encGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
                    encGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });
                    encGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(85) });
                    encGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(105) });
                    encGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
                    encGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                    var eb0 = new Border { Padding = new Thickness(4, 1, 4, 1), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(0, 0, 1, 0), Child = new TextBlock { Text = enc.EncounterNumber, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 101, 142)), FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, FontSize = 10, VerticalAlignment = VerticalAlignment.Center } };
                    var eb1 = new Border { Padding = new Thickness(4, 1, 4, 1), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(0, 0, 1, 0), Child = new TextBlock { Text = enc.Facility, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center } };
                    var eb2 = new Border { Padding = new Thickness(4, 1, 4, 1), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(0, 0, 1, 0), Child = new TextBlock { Text = enc.EncounterType, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center } };
                    var eb3 = new Border { Padding = new Thickness(4, 1, 4, 1), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(0, 0, 1, 0), Child = new TextBlock { Text = enc.DateOfService, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center } };
                    var eb4 = new Border { Padding = new Thickness(4, 1, 4, 1), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(0, 0, 1, 0), Child = new TextBlock { Text = enc.Resource, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center } };
                    var eb5 = new Border { Padding = new Thickness(4, 1, 4, 1), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(0, 0, 1, 0), Child = new TextBlock { Text = enc.Guarantor, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center } };
                    var eb6 = new Border { Padding = new Thickness(4, 1, 4, 1), Child = new TextBlock { Text = enc.DischargeDate, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 71, 85, 105)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center } };

                    Grid.SetColumn(eb0, 0); Grid.SetColumn(eb1, 1); Grid.SetColumn(eb2, 2); Grid.SetColumn(eb3, 3);
                    Grid.SetColumn(eb4, 4); Grid.SetColumn(eb5, 5); Grid.SetColumn(eb6, 6);

                    encGrid.Children.Add(eb0); encGrid.Children.Add(eb1); encGrid.Children.Add(eb2); encGrid.Children.Add(eb3);
                    encGrid.Children.Add(eb4); encGrid.Children.Add(eb5); encGrid.Children.Add(eb6);

                    encBorder.Child = encGrid;
                    EncounterSearchResultsPanel.Children.Add(encBorder);
                    encIdx++;
                }
            }
            else
            {
                if (EncounterSearchEmptyPromptText != null)
                {
                    EncounterSearchEmptyPromptText.Text = "No encounters found for selected person.";
                    EncounterSearchEmptyPromptText.Visibility = Visibility.Visible;
                }
            }
        }
    }

    private void OnPersonSearchSelectClick(object sender, RoutedEventArgs e)
    {
        if (_selectedPersonRecord != null)
        {
            SelectAndOpenPerson(_selectedPersonRecord);
        }
    }

    public void UpdatePatientBanner(string name, string mrn = "AVX-SL-A1H4XE", string dob = "3/22/1984", string age = "39 years", string sex = "Female", string allergies = "Allergies: shellfish", string doseWt = "Dose Wt: 80.000 kg (04/25/2021)", string healthLife = "HealtheLife: No", string ltd = "LTD", string clinic = "Clinic: O1XTQ", string codeStatus = "Code Status: Active", string loc = "Loc: GLW-01", string nominee = "Nominee: Mr. Ajan singh", string fin = "Inpatient FIN: 00096528415 [Admit Dt: 10/8/2020 3:14:12 PM CDT]")
    {
        if (BannerPatientNameText != null) BannerPatientNameText.Text = name;
        if (BannerAllergiesText != null) BannerAllergiesText.Text = allergies;
        if (BannerDobText != null) BannerDobText.Text = dob.StartsWith("DOB:") ? dob : $"DOB: {dob}";
        if (BannerDoseWeightText != null) BannerDoseWeightText.Text = doseWt;
        if (BannerHealtheLifeText != null) BannerHealtheLifeText.Text = healthLife;
        if (BannerAgeText != null) BannerAgeText.Text = age.StartsWith("Age:") ? age : $"Age: {age}";
        if (BannerLtdText != null) BannerLtdText.Text = ltd;
        if (BannerClinicText != null) BannerClinicText.Text = clinic;
        if (BannerSexText != null) BannerSexText.Text = sex.StartsWith("Sex:") ? sex : $"Sex: {sex}";
        if (BannerCodeStatusText != null) BannerCodeStatusText.Text = codeStatus;
        if (BannerLocText != null) BannerLocText.Text = loc;
        if (BannerMrnText != null) BannerMrnText.Text = mrn.StartsWith("MRN:") ? mrn : $"MRN: {mrn}";
        if (BannerNomineeText != null) BannerNomineeText.Text = nominee;
        if (BannerFinText != null) BannerFinText.Text = fin;
    }

    private string _currentSelectedPatientName = "JOHN DOE";
    private string _currentSelectedMrn = "AVX-SL-A1H4XE";
    private Guid? _currentSelectedPatientId = null;

    public void ShowPatientProfile(PatientDto patient)
    {
        var profile = new PatientClinicalProfile
        {
            Name = patient.FullName,
            Mrn = patient.MedicalRecordNumber,
            Dob = patient.DateOfBirthFormatted,
            Age = CalculateAge(patient.DateOfBirth),
            Gender = patient.Gender,
            BloodType = "A+",
            Phone = patient.PhoneNumber,
            Address = patient.Address,
            Status = patient.Status,
            AttendingMd = patient.AttendingPhysician ?? "Dr. Robert Axio, MD",
            Allergies = "No Known Drug Allergies (NKDA)",
            DoseWt = "Dose Wt: 70.000 kg",
            HealtheLife = "Yes",
            Clinic = !string.IsNullOrEmpty(patient.Department) ? $"Clinic: {patient.Department}" : "Clinic: General",
            CodeStatus = "Code Status: Full Code",
            Location = "Loc: Main Facility",
            Nominee = "Nominee: Primary Contact",
            Fin = $"Inpatient FIN: {patient.Id.ToString()[..8].ToUpperInvariant()}",
            Notes = new List<(string, string, string, string)>
            {
                ("Inpatient Admission Assessment", "Today 08:30 AM", patient.AttendingPhysician ?? "Dr. Robert Axio, MD", $"Patient {patient.FullName} admitted for clinical evaluation. Vitals stable, acute care protocol active."),
                ("Post-Operative Progress Note", "Yesterday 03:15 PM", "Dr. Sarah Miller, MD", "Patient is alert, oriented x4. Surgical site clean, dry and intact. Pain well controlled on oral analgesics."),
                ("Diagnostic Radiology & Imaging", "10/24/2026 11:00 AM", "Dr. Alan Reed, MD", "PA and lateral chest radiograph demonstrates clear lung fields without consolidation.")
            }
        };

        _currentSelectedPatientName = profile.Name;
        _currentSelectedMrn = profile.Mrn;
        _currentSelectedPatientId = patient.Id;

        UpdatePatientBanner(
            name: profile.Name,
            mrn: profile.Mrn,
            dob: profile.Dob,
            age: profile.Age,
            sex: profile.Gender,
            allergies: profile.Allergies,
            doseWt: profile.DoseWt,
            healthLife: profile.HealtheLife,
            clinic: profile.Clinic,
            codeStatus: profile.CodeStatus,
            loc: profile.Location,
            nominee: profile.Nominee,
            fin: profile.Fin
        );

        if (PermanentFooterPatientText != null)
        {
            PermanentFooterPatientText.Text = $"Patient: {profile.Name} ( MRN: {profile.Mrn} )";
        }

        if (PatientProfileViewControl != null)
        {
            PatientProfileViewControl.SetPatient(profile);
        }

        ResetAllRibbonTabHighlights();
        string tabTitle = $"Patient Profile: {profile.Name}";
        OpenOrActivateTab("patient_profile", tabTitle, "Patient Profile", PatientProfileViewControl, isCloseable: false);
    }

    private static string CalculateAge(DateTime? dob)
    {
        if (!dob.HasValue) return "Unknown";
        var today = DateTime.Today;
        var age = today.Year - dob.Value.Year;
        if (dob.Value.Date > today.AddYears(-age)) age--;
        return $"{age} years";
    }

    public void UpdateUserIdentityDisplay()
    {
        var authService = App.Services.GetService<IAuthenticationService>();
        if (authService != null && authService.CurrentUser != null)
        {
            var user = authService.CurrentUser;
            if (LoggedInUserTextBlock != null)
            {
                LoggedInUserTextBlock.Text = !string.IsNullOrWhiteSpace(user.FullName) ? user.FullName : user.Email;
            }
            if (LoggedInUserRoleTextBlock != null)
            {
                var role = user.Roles.FirstOrDefault() ?? "Operator";
                LoggedInUserRoleTextBlock.Text = role.ToUpperInvariant();
            }
        }
        else
        {
            if (LoggedInUserTextBlock != null) LoggedInUserTextBlock.Text = "Not Logged In";
            if (LoggedInUserRoleTextBlock != null) LoggedInUserRoleTextBlock.Text = "ANONYMOUS";
        }
    }

    public void ShowPatientProfileByName(string patientName)
    {
        var profile = GetClinicalProfileForPatient(patientName);
        _currentSelectedPatientName = profile.Name;
        _currentSelectedMrn = profile.Mrn;
        _currentSelectedPatientId = null;

        // Update Top Demographic Banner
        UpdatePatientBanner(
            name: profile.Name,
            mrn: profile.Mrn,
            dob: profile.Dob,
            age: profile.Age,
            sex: profile.Gender,
            allergies: profile.Allergies,
            doseWt: profile.DoseWt,
            healthLife: profile.HealtheLife,
            clinic: profile.Clinic,
            codeStatus: profile.CodeStatus,
            loc: profile.Location,
            nominee: profile.Nominee,
            fin: profile.Fin
        );

        // Update Permanent Bottom Status Bar
        if (PermanentFooterPatientText != null)
        {
            PermanentFooterPatientText.Text = $"Patient: {profile.Name} ( MRN: {profile.Mrn} )";
        }

        // Update Patient Profile View content
        if (PatientProfileViewControl != null)
        {
            PatientProfileViewControl.SetPatient(profile);
        }

        // Switch to Patient Profile Tab
        ResetAllRibbonTabHighlights();
        string tabTitle = $"Patient Profile: {profile.Name}";
        OpenOrActivateTab("patient_profile", tabTitle, "Patient Profile", PatientProfileViewControl, isCloseable: false);
    }

    public PatientClinicalProfile GetClinicalProfileForPatient(string query)
    {
        string norm = (query ?? "JOHN DOE").Trim().ToUpperInvariant();

        if (norm.Contains("JOHN") || norm.Contains("DOE") || string.IsNullOrWhiteSpace(query))
        {
            return new PatientClinicalProfile
            {
                Name = "JOHN DOE",
                Mrn = "AVX-SL-A1H4XE",
                Dob = "3/22/1984",
                Age = "39 years",
                Gender = "Female",
                BloodType = "A+",
                Phone = "(416) 555-0192",
                Address = "742 Evergreen Terrace, Toronto, ON",
                Status = "Active Inpatient",
                AttendingMd = "Dr. Sarah Miller, MD",
                Allergies = "Allergies: shellfish",
                DoseWt = "Dose Wt: 80.000 kg (04/25/2021)",
                HealtheLife = "HealtheLife: No",
                Clinic = "Clinic: O1XTQ",
                CodeStatus = "Code Status: Active",
                Location = "Loc: GLW-01",
                Nominee = "Nominee: Mr. Ajan singh",
                Fin = "Inpatient FIN: 00096528415 [Admit Dt: 10/8/2020 3:14:12 PM CDT]",
                ImplantLot = "",
                DermalMatrix = "",
                OpDescription = "",
                Comments = "",
                OtherComments = "I am signing this report at the direction of administration, in the absence of Cerner Surgeon 1.",
                Notes = new List<(string, string, string, string)>
                {
                    ("Post-Operative Progress Note", "Today 08:30 AM", "Dr. Sarah Miller, MD", "Patient is alert, oriented x4. Surgical site clean, dry and intact. Pain well controlled on oral analgesics. Tolerating regular diet."),
                    ("Pre-Anesthetic Evaluation", "Yesterday 04:15 PM", "Dr. Alan Reed, MD (Anesthesiology)", "ASA Class II. Airway Mallampati Class 1. No contraindications to general endotracheal anesthesia."),
                    ("Nursing Admission Assessment", "10/06/2025 03:30 PM", "Jane Doe, RN", "Vitals stable upon unit arrival. Fall risk assessment score: Low. Allergy bracelet applied.")
                },
                AllergyList = new List<(string, string, string, string)>
                {
                    ("Shellfish", "Anaphylaxis / Hives", "Severe", "Food"),
                    ("Penicillin", "Maculopapular Rash", "Moderate", "Drug"),
                    ("Latex", "Contact Dermatitis", "Mild", "Environmental")
                },
                Diagnoses = new List<(string, string, string, string, string)>
                {
                    ("K40.90", "Unilateral inguinal hernia, without obstruction or gangrene", "Principal", "10/06/2025", "Active"),
                    ("I10", "Essential (primary) hypertension", "Chronic", "04/12/2018", "Active"),
                    ("E78.5", "Hyperlipidemia, unspecified", "Secondary", "09/19/2020", "Active")
                },
                Medications = new List<(string, string, string, string, string)>
                {
                    ("Cefazolin IV", "2 g", "Intravenous", "Q8H x 3 doses", "Active"),
                    ("Acetaminophen PO", "650 mg", "Oral", "Q6H PRN Pain", "Active"),
                    ("Lisinopril PO", "10 mg", "Oral", "Daily (Morning)", "Active"),
                    ("Enoxaparin SubQ", "40 mg", "Subcutaneous", "Daily (DVT Prophylaxis)", "Active")
                },
                Histories = new List<(string, string)>
                {
                    ("Past Medical History", "Hypertension (diagnosed 2018), Hyperlipidemia."),
                    ("Past Surgical History", "Appendectomy (2004), Right knee arthroscopy (2015)."),
                    ("Family History", "Father: Myocardial infarction at age 62. Mother: Type 2 Diabetes."),
                    ("Social History", "Non-smoker, occasional social alcohol, denies illicit substances.")
                },
                Insurance = ("Sun Life Financial Healthcare", "POL-99281-01", "GRP-7741", "Self (John Doe)", "Comprehensive Major Medical")
            };
        }

        if (norm.Contains("MOCK") || norm.Contains("AXIO"))
        {
            return new PatientClinicalProfile
            {
                Name = "AXIO, MOCK",
                Mrn = "AVX-SL-A1H4XE",
                Dob = "08/08/1996",
                Age = "30",
                Gender = "Male",
                BloodType = "O+",
                Phone = "(604) 924-3657",
                Address = "123 Medical Center Way, Vancouver, BC",
                Status = "Active Inpatient",
                AttendingMd = "Dr. Robert Axio, MD",
                Allergies = "Allergies: Penicillin, Shellfish",
                DoseWt = "Dose Wt: 76.500 kg (05/10/2024)",
                HealtheLife = "HealtheLife: Yes",
                Clinic = "Clinic: 01XTQ",
                CodeStatus = "Code Status: Full Code",
                Location = "Loc: GLW-01",
                Nominee = "Nominee: Mr. Ajan Singh (Father)",
                Fin = "Inpatient FIN: 00095526415 [Admit Dt: 10/6/2025 3:14:12 PM CDT]",
                ImplantLot = "LOT-AXIO-77291-MED",
                DermalMatrix = "No",
                OpDescription = "Endoscopic exploration & diagnostic tissue biopsy",
                Comments = "Procedure completed successfully without complications.",
                OtherComments = "I am signing this report at the direction of administration, in the absence of AxioVital Surgeon 1.",
                Notes = new List<(string, string, string, string)>
                {
                    ("Admission Clinical Assessment", "Today 09:00 AM", "Dr. Robert Axio, MD", "Patient admitted for routine diagnostic evaluation. Vital signs stable, afebrile."),
                    ("Pharmacy Consult Note", "Yesterday 02:30 PM", "Lisa Wong, PharmD", "Penicillin allergy confirmed. Ciprofloxacin prescribed with renal adjustment.")
                },
                AllergyList = new List<(string, string, string, string)>
                {
                    ("Penicillin", "Anaphylactic shock", "Severe", "Drug"),
                    ("Shellfish", "Urticaria / Hives", "Moderate", "Food")
                },
                Diagnoses = new List<(string, string, string, string, string)>
                {
                    ("R10.9", "Abdominal pain, unspecified", "Principal", "10/05/2025", "Active"),
                    ("K21.9", "Gastro-esophageal reflux disease without esophagitis", "Secondary", "02/11/2022", "Active")
                },
                Medications = new List<(string, string, string, string, string)>
                {
                    ("Pantoprazole PO", "40 mg", "Oral", "Daily (Morning AC)", "Active"),
                    ("Ciprofloxacin IV", "400 mg", "Intravenous", "Q12H", "Active"),
                    ("Acetaminophen PO", "500 mg", "Oral", "Q4H PRN Pain", "Active")
                },
                Histories = new List<(string, string)>
                {
                    ("Past Medical History", "GERD, Seasonal allergic rhinitis."),
                    ("Past Surgical History", "Tonsillectomy (2008)."),
                    ("Family History", "No family history of coronary artery disease or malignancy.")
                },
                Insurance = ("Pacific Blue Cross", "PBC-882910-01", "GRP-94821", "Self (Mock Axio)", "Comprehensive Platinum Plan")
            };
        }
        else if (norm.Contains("NEWMERGE") || norm.Contains("TEST, NEW"))
        {
            return new PatientClinicalProfile
            {
                Name = "TEST, NEWMERGE ONE",
                Mrn = "64802090",
                Dob = "01/01/1951",
                Age = "75",
                Gender = "Female",
                BloodType = "B+",
                Phone = "(514) 888-2931",
                Address = "45 Rue Sainte-Catherine, Montreal, QC",
                Status = "Observation",
                AttendingMd = "Dr. Jean-Luc Girard, MD",
                Allergies = "Allergies: Latex, Sulfa",
                DoseWt = "Dose Wt: 62.000 kg (01/15/2025)",
                HealtheLife = "HealtheLife: No",
                Clinic = "Clinic: SURG-03",
                CodeStatus = "Code Status: DNR",
                Location = "Loc: 3W-302-B",
                Nominee = "Nominee: Marie Tremblay (Daughter)",
                Fin = "Inpatient FIN: 00094118274 [Admit Dt: 11/12/2025 08:30:00 AM EST]",
                ImplantLot = "LOT-MRG-99214",
                DermalMatrix = "Yes",
                OpDescription = "Bilateral knee arthroplasty tissue stabilization",
                Comments = "Post-operative recovery smooth. Physical therapy initiated.",
                OtherComments = "Verified by Dr. Girard.",
                Notes = new List<(string, string, string, string)>
                {
                    ("Surgical Discharge Summary", "11/14/2025", "Dr. Jean-Luc Girard, MD", "Wound healing well. Home health nursing and PT scheduled."),
                    ("Cardiology Clearance", "11/11/2025", "Dr. Marc Dupont, MD", "Cleared for elective orthopedic procedure. Echo LVEF 55%.")
                },
                AllergyList = new List<(string, string, string, string)>
                {
                    ("Latex", "Contact dermatitis & bronchospasm", "Severe", "Environmental"),
                    ("Sulfa Drugs", "Diffuse Erythema", "Moderate", "Drug")
                },
                Diagnoses = new List<(string, string, string, string, string)>
                {
                    ("M17.0", "Bilateral primary osteoarthritis of knee", "Principal", "11/12/2025", "Active"),
                    ("I10", "Essential hypertension", "Chronic", "03/04/2010", "Active")
                },
                Medications = new List<(string, string, string, string, string)>
                {
                    ("Amlodipine PO", "5 mg", "Oral", "Daily", "Active"),
                    ("Oxycodone PO", "5 mg", "Oral", "Q4H PRN severe pain", "Active")
                },
                Histories = new List<(string, string)>
                {
                    ("Past Medical History", "Osteoarthritis, Osteoporosis, Hypertension."),
                    ("Surgical History", "Cholecystectomy (1998), Total Hip Arthroplasty (2016).")
                },
                Insurance = ("RAMQ / Medavie Blue Cross", "MED-491028-11", "GRP-3310", "Marie Tremblay", "Senior Extended Care")
            };
        }
        else if (norm.Contains("PHARMDRC") || norm.Contains("EIGHTMONTH"))
        {
            return new PatientClinicalProfile
            {
                Name = "PHARMDRC, EIGHTMONTH",
                Mrn = "64802042",
                Dob = "09/22/2023",
                Age = "8 mos",
                Gender = "Male",
                BloodType = "O+",
                Phone = "(604) 333-7890",
                Address = "888 Burrard St, Vancouver, BC",
                Status = "Active Inpatient",
                AttendingMd = "Dr. Lisa Wang, MD (Pediatrics)",
                Allergies = "Allergies: NKA",
                DoseWt = "Dose Wt: 8.400 kg (02/14/2024)",
                HealtheLife = "HealtheLife: Yes",
                Clinic = "Clinic: PEDS-01",
                CodeStatus = "Code Status: Full Code",
                Location = "Loc: PEDS-104",
                Nominee = "Nominee: Elena Chen (Mother)",
                Fin = "Inpatient FIN: 00095882190 [Admit Dt: 01/15/2026 10:15:00 AM PST]",
                ImplantLot = "N/A",
                DermalMatrix = "No",
                OpDescription = "Pediatric developmental screening & bronchiolitis monitoring",
                Comments = "Infant feeding well, respiratory rate normal on room air.",
                OtherComments = "Discharge anticipated within 24 hours.",
                Notes = new List<(string, string, string, string)>
                {
                    ("Pediatric Daily Progress Note", "Today 07:45 AM", "Dr. Lisa Wang, MD", "Lungs clear bilaterally. Hydration status optimal.")
                },
                AllergyList = new List<(string, string, string, string)>
                {
                    ("No Known Allergies", "None reported", "None", "General")
                },
                Diagnoses = new List<(string, string, string, string, string)>
                {
                    ("J21.0", "Acute bronchiolitis due to respiratory syncytial virus", "Principal", "01/15/2026", "Active")
                },
                Medications = new List<(string, string, string, string, string)>
                {
                    ("Normal Saline Nasal Drops", "2 drops", "Nasal", "Q4H PRN congestion", "Active"),
                    ("Infant Acetaminophen PO", "100 mg", "Oral", "Q4-6H PRN fever > 38.5C", "Active")
                },
                Histories = new List<(string, string)>
                {
                    ("Birth History", "Born full-term (39 weeks) via spontaneous vaginal delivery, APGAR 9/10."),
                    ("Immunization History", "Up to date for 6-month vaccinations.")
                },
                Insurance = ("BC Medical Services Plan", "MSP-8391024-9", "GRP-PROV", "Elena Chen", "Provincial Infant Coverage")
            };
        }
        else if (norm.Contains("ADAMS") || norm.Contains("ELEANOR"))
        {
            return new PatientClinicalProfile
            {
                Name = "ADAMS, ELEANOR",
                Mrn = "1000245690",
                Dob = "04/18/1958",
                Age = "67",
                Gender = "Female",
                BloodType = "A-",
                Phone = "(250) 412-8823",
                Address = "1020 Victoria Ave, Victoria, BC",
                Status = "Active Inpatient",
                AttendingMd = "Dr. Marcus Sterling, MD",
                Allergies = "Allergies: Aspirin, NSAIDs",
                DoseWt = "Dose Wt: 68.200 kg (02/01/2026)",
                HealtheLife = "HealtheLife: Yes",
                Clinic = "Clinic: CARD-04",
                CodeStatus = "Code Status: Full Code",
                Location = "Loc: CARD-04",
                Nominee = "Nominee: James Adams (Spouse)",
                Fin = "Inpatient FIN: 00097120391 [Admit Dt: 02/10/2026 09:45:00 AM PST]",
                ImplantLot = "LOT-STENT-88392",
                DermalMatrix = "No",
                OpDescription = "Percutaneous coronary intervention with drug-eluting stent",
                Comments = "Good hemostasis achieved via radial access band.",
                OtherComments = "Transfer to telemetry ward complete.",
                Notes = new List<(string, string, string, string)>
                {
                    ("Cardiology Post-Cath Note", "02/10/2026 02:00 PM", "Dr. Marcus Sterling, MD", "Successful PCI to LAD with 3.0x18mm DES. TIMI 3 flow restored.")
                },
                AllergyList = new List<(string, string, string, string)>
                {
                    ("Aspirin", "Bronchospasm / Angioedema", "Severe", "Drug")
                },
                Diagnoses = new List<(string, string, string, string, string)>
                {
                    ("I21.0", "ST elevation (STEMI) myocardial infarction of anterior wall", "Principal", "02/10/2026", "Active"),
                    ("E11.9", "Type 2 diabetes mellitus without complications", "Secondary", "05/14/2012", "Active")
                },
                Medications = new List<(string, string, string, string, string)>
                {
                    ("Clopidogrel PO", "75 mg", "Oral", "Daily", "Active"),
                    ("Atorvastatin PO", "80 mg", "Oral", "Nightly", "Active"),
                    ("Metoprolol Tartrate PO", "25 mg", "Oral", "BID", "Active")
                },
                Histories = new List<(string, string)>
                {
                    ("Medical History", "Type 2 Diabetes, Coronary Artery Disease, Dyslipidemia."),
                    ("Family History", "Mother deceased age 70 from stroke.")
                },
                Insurance = ("Great-West Life", "GWL-774910-02", "GRP-1829", "James Adams", "Cardiology Preferred Provider")
            };
        }

        // Generic Dynamic Clinical Profile Generator for any Patient
        string cleanName = string.IsNullOrWhiteSpace(query) ? "JOHN DOE" : query.Trim();
        int hash = Math.Abs(cleanName.GetHashCode());
        int ageNum = 20 + (hash % 60);
        string gender = (hash % 2 == 0) ? "Female" : "Male";
        string mrnNum = $"AVX-{(100000 + (hash % 899999))}";
        string locRoom = $"GLW-0{(1 + (hash % 8))}";

        return new PatientClinicalProfile
        {
            Name = cleanName,
            Mrn = mrnNum,
            Dob = $"{1 + (hash % 12):D2}/{1 + (hash % 28):D2}/{DateTime.Now.Year - ageNum}",
            Age = $"{ageNum}",
            Gender = gender,
            BloodType = (hash % 4 == 0) ? "O+" : (hash % 4 == 1) ? "A+" : (hash % 4 == 2) ? "B+" : "AB+",
            Phone = $"({200 + (hash % 700)}) {300 + (hash % 600):D3}-{1000 + (hash % 8999):D4}",
            Address = $"{100 + (hash % 900)} Metro Healthcare Blvd, Suite {10 + (hash % 90)}",
            Status = "Active Inpatient",
            AttendingMd = "Dr. Sarah Miller, MD",
            Allergies = (hash % 3 == 0) ? "Allergies: shellfish" : (hash % 3 == 1) ? "Allergies: Penicillin, Sulfa" : "Allergies: NKA",
            DoseWt = $"Dose Wt: {55.0 + (hash % 40):F3} kg ({DateTime.Now.AddDays(-15):MM/dd/yyyy})",
            HealtheLife = (hash % 2 == 0) ? "HealtheLife: Yes" : "HealtheLife: No",
            Clinic = $"Clinic: 01XTQ",
            CodeStatus = "Code Status: Active",
            Location = $"Loc: {locRoom}",
            Nominee = $"Nominee: Mr. Ajan singh",
            Fin = $"Inpatient FIN: {hash % 10000000000:D11} [Admit Dt: 10/6/2020 3:14:12 PM CDT]",
            ImplantLot = $"LOT-{hash % 100000:D5}-AXIOVITAL",
            DermalMatrix = "No",
            OpDescription = "Routine clinical examination & procedure",
            Comments = "Patient comfortable, vitals stable, regular diet tolerated.",
            OtherComments = "I am signing this report at the direction of administration, in the absence of AxioVital Surgeon 1.",
            Notes = new List<(string, string, string, string)>
            {
                ("Clinical Progress Note", "Today 08:30 AM", "Dr. Sarah Miller, MD", $"Patient {cleanName} is alert and oriented x4. Treatment plan progressing on schedule."),
                ("Nursing Shift Note", "Today 06:00 AM", "Jane Doe, RN", "Vitals within normal limits overnight. No acute complaints.")
            },
            AllergyList = new List<(string, string, string, string)>
            {
                ("Shellfish", "Urticaria", "Mild", "Food"),
                ("Penicillin", "Rash", "Moderate", "Drug")
            },
            Diagnoses = new List<(string, string, string, string, string)>
            {
                ("R10.9", "Abdominal discomfort, unspecified", "Principal", DateTime.Now.AddDays(-3).ToString("MM/dd/yyyy"), "Active"),
                ("I10", "Essential hypertension", "Secondary", "01/10/2019", "Active")
            },
            Medications = new List<(string, string, string, string, string)>
            {
                ("Acetaminophen PO", "650 mg", "Oral", "Q6H PRN Pain", "Active"),
                ("Normal Saline IV", "1000 mL", "Intravenous", "75 mL/hr", "Active")
            },
            Histories = new List<(string, string)>
            {
                ("Past Medical History", "Hypertension, Seasonal allergies."),
                ("Family History", "Non-contributory.")
            },
            Insurance = ("AxioVital Standard Health Plan", $"POL-{hash % 100000:D6}", "GRP-8819", $"Self ({cleanName})", "Comprehensive Inpatient")
        };
    }

    private async void OnHeaderSearchBoxKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Escape && sender is TextBox escTb)
        {
            if (!string.IsNullOrEmpty(escTb.Text))
            {
                escTb.Text = string.Empty;
            }
            else
            {
                this.Focus(FocusState.Programmatic);
            }
            e.Handled = true;
            return;
        }

        if (e.Key == Windows.System.VirtualKey.Enter && sender is TextBox tb && !string.IsNullOrWhiteSpace(tb.Text))
        {
            e.Handled = true;
            string query = tb.Text.Trim();
            await ExecuteAxioVitalSearchAsync(query);
        }
    }

    private async Task ExecuteAxioVitalSearchAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return;

        string normalized = query.Trim().ToLowerInvariant();

        // 1. Direct navigation for any AxioVital views, tools, and clinical modules
        if (normalized is "analytics" or "analytic" or "reports" or "report" or "stats" or "statistics" or "kpis")
        {
            ShowAnalyticsView();
            return;
        }
        if (normalized is "scheduler" or "schedule" or "appointments" or "appointment" or "calendar" or "sched")
        {
            ShowSchedulerView();
            return;
        }
        if (normalized is "care pathways" or "pathways" or "pathway" or "care pathway" or "carepathway" or "protocols")
        {
            OpenCarePathwaysView();
            return;
        }
        if (normalized is "file manager" or "files" or "file" or "documents" or "document" or "scans" or "records manager")
        {
            OpenFileManagerView();
            return;
        }
        if (normalized is "message center" or "messages" or "message" or "inbox" or "mail" or "secure mail" or "msg")
        {
            ShowMessageCenterView();
            return;
        }
        if (normalized is "notifications" or "notification" or "alerts" or "alert" or "reminders")
        {
            ShowNotificationsView();
            return;
        }
        if (normalized is "orders" or "order sets" or "order set" or "prescriptions" or "med orders" or "pharmacy orders")
        {
            ShowOrdersView();
            return;
        }
        if (normalized is "labs" or "lab" or "laboratory" or "lab results" or "bloodwork" or "pathology")
        {
            ShowLabsView();
            return;
        }
        if (normalized is "bed transfer" or "bed transfers" or "transfers" or "transfer" or "beds" or "bed tracking")
        {
            OpenBedTransferPopup();
            return;
        }
        if (normalized is "physician handoff" or "handoff" or "shift handoff" or "physician handoffs" or "signout")
        {
            ShowPhysicianHandoffView();
            return;
        }
        if (normalized is "quality measures" or "quality" or "measures" or "compliance" or "audit")
        {
            ShowQualityMeasuresView();
            return;
        }
        if (normalized is "discharge list" or "discharges" or "discharge" or "discharged")
        {
            ShowDischargeListView();
            return;
        }
        if (normalized is "referrals" or "referral" or "referrals transfer" or "referral transfer")
        {
            ShowReferralsTransferListView();
            return;
        }
        if (normalized is "growth chart" or "growth" or "pediatric growth" or "pediatrics")
        {
            ShowGrowthChartView();
            return;
        }
        if (normalized is "histories chart" or "history chart" or "histories" or "history" or "past history")
        {
            ShowHistoriesChartView();
            return;
        }
        if (normalized is "ongoing activities" or "activities" or "tasks" or "worklist")
        {
            ShowOngoingActivitiesView();
            return;
        }
        if (normalized is "customised" or "custom" or "preferences" or "custom view")
        {
            ShowCustomisedView();
            return;
        }
        if (normalized is "care workflow" or "workflow" or "workflows")
        {
            ShowCareWorkflowView();
            return;
        }
        if (normalized is "uptodate" or "clinical reference" or "lexicomp" or "up to date")
        {
            ShowUpToDateView();
            return;
        }
        if (normalized is "developer" or "devtools" or "dev panel" or "developer panel" or "console" or "debug")
        {
            OpenDeveloperPanel();
            return;
        }
        if (normalized is "quick panel" or "quick menu" or "launcher")
        {
            ToggleQuickPanel();
            return;
        }
        if (normalized is "person search" or "search person" or "find patient" or "lookup")
        {
            OpenPersonSearch();
            return;
        }
        if (normalized is "new patient" or "add patient" or "register patient" or "registration")
        {
            OpenPatientDetailsPopupForNew();
            return;
        }
        if (normalized is "medications" or "medication list" or "drugs" or "meds")
        {
            OpenMedicationListPopup();
            return;
        }
        if (normalized is "patient list" or "patients" or "patient roster" or "census")
        {
            ShowPatientListView();
            return;
        }
        if (normalized is "home" or "overview")
        {
            ShowHomeView();
            return;
        }

        // 2. Direct sub-sections inside Patient Profile
        if (normalized is "allergies" or "allergy")
        {
            ShowPatientProfileView();
            PatientProfileViewControl?.SelectSection("allergies");
            return;
        }
        if (normalized is "diagnoses" or "diagnosis" or "problems" or "conditions")
        {
            ShowPatientProfileView();
            PatientProfileViewControl?.SelectSection("diagnoses");
            return;
        }
        if (normalized is "documentation" or "notes" or "progress notes" or "clinical notes")
        {
            ShowPatientProfileView();
            PatientProfileViewControl?.SelectSection("documentation");
            return;
        }
        if (normalized is "mar" or "mar summary" or "med administration")
        {
            ShowPatientProfileView();
            PatientProfileViewControl?.SelectSection("mar_summary");
            return;
        }
        if (normalized is "vitals" or "flowsheet" or "interactive view" or "vital signs")
        {
            ShowPatientProfileView();
            PatientProfileViewControl?.SelectSection("interactive_view");
            return;
        }
        if (normalized is "demographics" or "patient info" or "demographic")
        {
            ShowPatientProfileView();
            PatientProfileViewControl?.SelectSection("patient_info");
            return;
        }
        if (normalized is "outside records")
        {
            ShowPatientProfileView();
            PatientProfileViewControl?.SelectSection("outside_records");
            return;
        }
        if (normalized is "clinical media" or "photos" or "media")
        {
            ShowPatientProfileView();
            PatientProfileViewControl?.SelectSection("clinical_media");
            return;
        }

        // 3. Order Searches (e.g., 'ORD-123', 'ORDER 456', 'LOT-', 'RX-')
        if (normalized.StartsWith("ord") || normalized.StartsWith("rx") || normalized.StartsWith("lot") || normalized.StartsWith("lab-"))
        {
            ShowOrdersView();
            return;
        }

        // 4. Patient Search via API / Patient Client Service
        try
        {
            var patientService = App.Services?.GetService<IPatientClientService>();
            if (patientService != null)
            {
                var matches = await patientService.GetPatientsAsync(query);
                var match = matches.FirstOrDefault(p =>
                    p.FullName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    p.MedicalRecordNumber.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    p.LastName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrEmpty(p.FirstName) && p.FirstName.Contains(query, StringComparison.OrdinalIgnoreCase)));
                if (match != null)
                {
                    ShowPatientProfile(match);
                    return;
                }
            }
        }
        catch { }

        // 5. Fallback: Show or generate matching patient profile by name/identifier
        ShowPatientProfileByName(query);
    }

    private void SelectAndOpenPerson(PersonSearchRecord person)
    {
        ClosePersonSearch();
        if (person.PatientDtoRef != null)
        {
            ShowPatientProfile(person.PatientDtoRef);
        }
        else
        {
            ShowPatientProfileByName(person.Name);
        }
    }
}
