using System;

namespace AxioVital.Desktop.Models.Contracts;

/// <summary>
/// Request payload for updating an existing patient record in AxioVital API.
/// </summary>
public sealed class PatientUpdateRequest
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public string? Status { get; set; }
    public string? AttendingPhysician { get; set; }
    public string? Department { get; set; }
    public string? AlertText { get; set; }
    public string? MedicareNo { get; set; }
    public string? InsuranceProvider { get; set; }
    public string? InsurancePolicyNo { get; set; }
}

