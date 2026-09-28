using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace AxioVital.Desktop.Views;

public class OrganizerOptimizationEventArgs : EventArgs
{
    public string DefaultOrganizerView { get; }
    public string MPageWorkflow { get; }

    public OrganizerOptimizationEventArgs(string defaultOrganizerView, string mPageWorkflow)
    {
        DefaultOrganizerView = defaultOrganizerView;
        MPageWorkflow = mPageWorkflow;
    }
}

public sealed partial class CustomisedView : UserControl
{
    public event EventHandler<OrganizerOptimizationEventArgs>? OptimizationApplied;
    public event EventHandler<string>? DefaultOrganizerNavigated;

    public string CurrentDefaultOrganizer { get; private set; } = "Message Centre";
    public string CurrentMPageWorkflow { get; private set; } = "General Medicine Workflow";

    private bool _isPinned = false;
    private DispatcherTimer? _toastTimer;

    public CustomisedView()
    {
        this.InitializeComponent();
        UpdateSummary();
    }

    private void OnDefaultOrganizerChecked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && rb.Content != null)
        {
            CurrentDefaultOrganizer = rb.Content.ToString() ?? "Message Centre";
            UpdateSummary();
        }
    }

    private void OnMPageWorkflowChecked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && rb.Content != null)
        {
            CurrentMPageWorkflow = rb.Content.ToString() ?? "General Medicine Workflow";
            UpdateSummary();
        }
    }

    private void UpdateSummary()
    {
        if (SelectedSummaryText != null)
        {
            SelectedSummaryText.Text = $"Active Preference: {CurrentDefaultOrganizer} | Workflow: {CurrentMPageWorkflow}";
        }
    }

    private void OnSaveButtonClicked(object sender, RoutedEventArgs e)
    {
        ApplyOptimization(showToast: true);
    }

    private void OnSaveAndApplyClicked(object sender, RoutedEventArgs e)
    {
        ApplyOptimization(showToast: true);
    }

    private void ApplyOptimization(bool showToast)
    {
        if (showToast && SaveToastBorder != null && SaveToastText != null)
        {
            SaveToastText.Text = $"Preferences saved: '{CurrentDefaultOrganizer}' optimized with {CurrentMPageWorkflow}.";
            SaveToastBorder.Visibility = Visibility.Visible;

            _toastTimer?.Stop();
            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            _toastTimer.Tick += (s, args) =>
            {
                SaveToastBorder.Visibility = Visibility.Collapsed;
                _toastTimer?.Stop();
            };
            _toastTimer.Start();
        }

        if (ToolbarStatusText != null)
        {
            ToolbarStatusText.Text = $"Active layout optimized for {CurrentDefaultOrganizer} ({CurrentMPageWorkflow})";
        }

        OptimizationApplied?.Invoke(this, new OrganizerOptimizationEventArgs(CurrentDefaultOrganizer, CurrentMPageWorkflow));
    }

    private void OnHomeButtonClicked(object sender, RoutedEventArgs e)
    {
        DefaultOrganizerNavigated?.Invoke(this, CurrentDefaultOrganizer);
    }

    private void OnPrintButtonClicked(object sender, RoutedEventArgs e)
    {
        if (ToolbarStatusText != null)
        {
            ToolbarStatusText.Text = "Organizer layout configuration sent to document queue / print preview.";
        }
    }

    private void OnPinButtonClicked(object sender, RoutedEventArgs e)
    {
        _isPinned = !_isPinned;
        if (PinIcon != null)
        {
            PinIcon.Foreground = _isPinned
                ? new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 10, 101, 142))
                : new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 85, 85, 85));
        }

        if (ToolbarStatusText != null)
        {
            ToolbarStatusText.Text = _isPinned
                ? "Customised Organizer tab pinned to top navigation."
                : "Customised Organizer unpinned.";
        }
    }

    private void OnSearchOptionsClicked(object sender, RoutedEventArgs e)
    {
        if (ToolbarStatusText != null)
        {
            ToolbarStatusText.Text = "Filter workflows or organizer tabs from the selection lists below.";
        }
    }

    private void OnResetClicked(object sender, RoutedEventArgs e)
    {
        if (RbMessageCentre != null)
        {
            RbMessageCentre.IsChecked = true;
        }

        CurrentDefaultOrganizer = "Message Centre";
        CurrentMPageWorkflow = "General Medicine Workflow";
        UpdateSummary();

        if (ToolbarStatusText != null)
        {
            ToolbarStatusText.Text = "Organizer preferences reset to defaults (Message Centre, General Medicine).";
        }
    }
}
