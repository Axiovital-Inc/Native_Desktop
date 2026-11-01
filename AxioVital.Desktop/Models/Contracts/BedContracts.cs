using System;

namespace AxioVital.Desktop.Models.Contracts;

public class BedDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string BedNumber { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Ward { get; set; } = string.Empty;
    public string? RoomNumber { get; set; }
    public string Status { get; set; } = "Available";
    public Guid? CurrentPatientId { get; set; }
    public string? CurrentPatientName { get; set; }
    public string? CurrentPatientMrn { get; set; }
    public DateTime? OccupiedSinceUtc { get; set; }
}

public class BedTransferDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientMrn { get; set; } = string.Empty;
    public DateTime TransferDateTimeUtc { get; set; }
    public string PerformedBy { get; set; } = string.Empty;
    public string TransferType { get; set; } = string.Empty;
    public string FromDepartment { get; set; } = string.Empty;
    public string? FromWard { get; set; }
    public string? FromBedNumber { get; set; }
    public string ToDepartment { get; set; } = string.Empty;
    public string ToWard { get; set; } = string.Empty;
    public string? ToBedNumber { get; set; }
    public string? Notes { get; set; }
}

public class CreateBedTransferRequest
{
    public Guid PatientId { get; set; }
    public string? PatientMrn { get; set; }
    public DateTime? TransferDateTimeUtc { get; set; }
    public string PerformedBy { get; set; } = string.Empty;
    public string TransferType { get; set; } = "Within Hospital";
    public string FromDepartment { get; set; } = string.Empty;
    public string? FromWard { get; set; }
    public string? FromBedNumber { get; set; }
    public string ToDepartment { get; set; } = string.Empty;
    public string ToWard { get; set; } = string.Empty;
    public string? ToBedNumber { get; set; }
    public string? Notes { get; set; }
}

public class CreateBedRequest
{
    public string BedNumber { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Ward { get; set; } = string.Empty;
    public string? RoomNumber { get; set; }
    public string Status { get; set; } = "Available";
}

