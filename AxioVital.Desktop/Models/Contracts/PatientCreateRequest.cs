using System;

namespace AxioVital.Desktop.Models.Contracts;

/// <summary>
/// Patient creation request payload sent to the AxioVital API.
/// </summary>
public sealed class PatientCreateRequest
{
    public string? MedicalRecordNumber { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Gender { get; set; } = "Unknown";
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public string? AttendingPhysician { get; set; }
    public string? Department { get; set; }
    public string? AlertText { get; set; }
    public string? MedicareNo { get; set; }
    public string? InsuranceProvider { get; set; }
    public string? InsurancePolicyNo { get; set; }
}
