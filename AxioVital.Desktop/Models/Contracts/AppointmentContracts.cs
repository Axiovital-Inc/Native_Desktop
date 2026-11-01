using System;

namespace AxioVital.Desktop.Models.Contracts;

public class AppointmentDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientMrn { get; set; } = string.Empty;
    public string AppointmentNumber { get; set; } = string.Empty;
    public DateTime ScheduledStartUtc { get; set; }
    public DateTime ScheduledEndUtc { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string VisitType { get; set; } = string.Empty;
    public string Status { get; set; } = "Scheduled";
    public string? ClinicalNotes { get; set; }
}

public class AppointmentRescheduleRequestDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid AppointmentId { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientMrn { get; set; } = string.Empty;
    public string RequestNumber { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
    public string Status { get; set; } = "Pending";
    public string RequestedBy { get; set; } = string.Empty;
    public DateTime RequestedAtUtc { get; set; }
    public DateTime? ProposedStartUtc { get; set; }
    public string? ProposedProvider { get; set; }
    public string? ProposedLocation { get; set; }
    public string? DecisionNotes { get; set; }
}

public class CreateAppointmentRequest
{
    public Guid PatientId { get; set; }
    public DateTime ScheduledStartUtc { get; set; }
    public DateTime ScheduledEndUtc { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string VisitType { get; set; } = "Consultation";
    public string? ClinicalNotes { get; set; }
}

public class RescheduleAppointmentRequest
{
    public DateTime NewStartUtc { get; set; }
    public DateTime NewEndUtc { get; set; }
    public string? NewProviderName { get; set; }
    public string? NewLocation { get; set; }
    public string? Reason { get; set; }
    public Guid? RescheduleRequestId { get; set; }
}

