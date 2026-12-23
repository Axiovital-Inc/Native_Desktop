using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using AxioVital.Domain.Models;

namespace AxioVital.App.Views;

public partial class SchedulerView : UserControl
{
    public ObservableCollection<AppointmentModel> Appointments { get; } = new();

    public SchedulerView()
    {
        InitializeComponent();
        SchedulerGrid.ItemsSource = Appointments;
        LoadDefaultSchedule();
    }

    private void LoadDefaultSchedule()
    {
        Appointments.Clear();
        var now = DateTime.Today;

        Appointments.Add(new AppointmentModel
        {
            PatientName = "Holden, James",
            AppointmentTime = now.AddHours(9),
            Department = "Cardiology Suite",
            DoctorName = "Dr. Herman Stewart, MD",
            Status = "Completed",
            Notes = "Post-procedure 24hr follow-up and echo review."
        });

        Appointments.Add(new AppointmentModel
        {
            PatientName = "Nagata, Naomi",
            AppointmentTime = now.AddHours(10).AddMinutes(30),
            Department = "Internal Medicine",
            DoctorName = "Dr. R. Sharma, MD",
            Status = "In Progress",
            Notes = "Diabetic medication review and HbA1c assessment."
        });

        Appointments.Add(new AppointmentModel
        {
            PatientName = "Burton, Amos",
            AppointmentTime = now.AddHours(13),
            Department = "Surgery Consultation",
            DoctorName = "Dr. K. Iyer, MD",
            Status = "Scheduled",
            Notes = "Pre-operative evaluation and surgical consent review."
        });

        Appointments.Add(new AppointmentModel
        {
            PatientName = "Draper, Roberta",
            AppointmentTime = now.AddHours(14).AddMinutes(15),
            Department = "Cardiology Suite",
            DoctorName = "Dr. Herman Stewart, MD",
            Status = "Scheduled",
            Notes = "Treadmill stress test and telemetry validation."
        });

        Appointments.Add(new AppointmentModel
        {
            PatientName = "Avasarala, Chrisjen",
            AppointmentTime = now.AddHours(16),
            Department = "Executive Health",
            DoctorName = "Dr. R. Sharma, MD",
            Status = "Scheduled",
            Notes = "Annual comprehensive executive health physical."
        });
    }

    private void BtnToday_Click(object sender, RoutedEventArgs e)
    {
        LoadDefaultSchedule();
    }

    private void BtnBookSlot_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Booking slot wizard launched.", "Scheduler", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}

