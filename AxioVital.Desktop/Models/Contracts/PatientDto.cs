using System;

namespace AxioVital.Desktop.Models.Contracts;

/// <summary>
/// Patient DTO returned by the AxioVital API.
/// </summary>
public sealed class PatientDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string MedicalRecordNumber { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public DateTime DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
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
    public DateTime CreatedAtUtc { get; set; }

    public string DateOfBirthFormatted => DateOfBirth == default ? "" : DateOfBirth.ToString("MM/dd/yyyy");
    public string CreatedAtFormatted => CreatedAtUtc == default ? "" : CreatedAtUtc.ToString("MM/dd/yy");

    public int Age
    {
        get
        {
            if (DateOfBirth == default) return 0;
            var today = DateTime.Today;
            var age = today.Year - DateOfBirth.Year;
            if (DateOfBirth.Date > today.AddYears(-age)) age--;
            return Math.Max(0, age);
        }
    }
}
