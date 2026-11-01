using System;

namespace AxioVital.Desktop.Models.Contracts;

public class CarePathwayCaseDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientMrn { get; set; } = string.Empty;
    public string AccessionNumber { get; set; } = string.Empty;
    public string ProcedureName { get; set; } = string.Empty;
    public string PatientType { get; set; } = "Inpatient";
    public string Priority { get; set; } = "Routine";
    public string Status { get; set; } = "Ordered";
    public DateTime RequestedDateTimeUtc { get; set; }
    public DateTime StatusDateTimeUtc { get; set; }
    public string PerformingLocation { get; set; } = string.Empty;
    public string? FinancialNumber { get; set; }
    public bool HasAllergies { get; set; }
    public string Modality { get; set; } = "XR";
}

public class CreateCarePathwayCaseRequest
{
    public Guid PatientId { get; set; }
    public string ProcedureName { get; set; } = string.Empty;
    public string PatientType { get; set; } = "Inpatient";
    public string Priority { get; set; } = "Routine";
    public string PerformingLocation { get; set; } = string.Empty;
    public string? FinancialNumber { get; set; }
    public bool HasAllergies { get; set; }
    public string Modality { get; set; } = "XR";
}

public class UpdateCarePathwayStatusRequest
{
    public string Status { get; set; } = string.Empty;
}

