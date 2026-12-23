using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using AxioVital.Domain.Models;

namespace AxioVital.App.Views;

public partial class MessageCenterView : UserControl
{
    public ObservableCollection<MessageCenterItem> Messages { get; } = new();

    public MessageCenterView()
    {
        InitializeComponent();
        MessagesGrid.ItemsSource = Messages;
        LoadDefaultMessages();
    }

    private void LoadDefaultMessages()
    {
        Messages.Clear();

        Messages.Add(new MessageCenterItem
        {
            Priority = "URGENT",
            SenderName = "Nurse Jenkins, RN",
            Subject = "Telemetry Alert - Patient Holden (Bed 04-B)",
            PatientName = "Holden, James (MRN-0010492)",
            DateTimeText = "12 mins ago",
            Status = "Unread",
            Comment = "Transient sinus tachycardia observed following physical ambulation. Vitals currently stable. Attending notified."
        });

        Messages.Add(new MessageCenterItem
        {
            Priority = "URGENT",
            SenderName = "Central Laboratory Service",
            Subject = "Critical Value Callback - Troponin Assays",
            PatientName = "Holden, James (MRN-0010492)",
            DateTimeText = "28 mins ago",
            Status = "Read",
            Comment = "Second troponin run completed with normal negative values. Protocol verified with Dr. Stewart."
        });

        Messages.Add(new MessageCenterItem
        {
            Priority = "Routine",
            SenderName = "Dr. R. Sharma, MD",
            Subject = "Cardiology Handoff & Co-Management",
            PatientName = "Nagata, Naomi (MRN-0010493)",
            DateTimeText = "1 hour ago",
            Status = "Read",
            Comment = "Reviewed inpatient medication adjustments. Patient clear for planned discharge tomorrow morning."
        });

        Messages.Add(new MessageCenterItem
        {
            Priority = "Routine",
            SenderName = "Discharge Planning Coordinator",
            Subject = "Home Health Referral Clearance",
            PatientName = "Draper, Roberta (MRN-0010495)",
            DateTimeText = "3 hours ago",
            Status = "Read",
            Comment = "Physical therapy evaluation complete. Patient meets criteria for outpatient home care program."
        });
    }

    private void BtnRefresh_Click(object sender, RoutedEventArgs e)
    {
        LoadDefaultMessages();
    }

    private void BtnNewMessage_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Compose Clinical Message Wizard opened.", "Message Center", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}

