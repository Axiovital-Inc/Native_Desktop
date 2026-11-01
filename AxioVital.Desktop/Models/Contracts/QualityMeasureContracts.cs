using System;

namespace AxioVital.Desktop.Models.Contracts;

public class QualityMeasureAttendanceDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string AttendanceNumber { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public string AgeBand { get; set; } = string.Empty;
    public string Diagnosis1 { get; set; } = string.Empty;
    public string? Diagnosis2 { get; set; }
    public string? Diagnosis3 { get; set; }
    public DateTime AttendanceDateUtc { get; set; }
    public string? Disposition { get; set; }
}

public class AgeBandSummaryDto
{
    public string AgeBand { get; set; } = string.Empty;
    public int FemaleCount { get; set; }
    public int MaleCount { get; set; }
    public int OtherCount { get; set; }
    public int TotalCount => FemaleCount + MaleCount + OtherCount;
}

public class CreateQualityMeasureAttendanceRequest
{
    public string Gender { get; set; } = string.Empty;
    public string AgeBand { get; set; } = string.Empty;
    public string Diagnosis1 { get; set; } = string.Empty;
    public string? Diagnosis2 { get; set; }
    public string? Diagnosis3 { get; set; }
    public DateTime? AttendanceDateUtc { get; set; }
    public string? Disposition { get; set; }
}

