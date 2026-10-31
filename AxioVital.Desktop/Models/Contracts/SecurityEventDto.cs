using System;

namespace AxioVital.Desktop.Models.Contracts;

/// <summary>
/// Security event log entry for compliance review in AxioVital API.
/// </summary>
public sealed class SecurityEventDto
{
    public Guid Id { get; set; }
    public Guid? TenantId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public Guid? ActorId { get; set; }
    public string? ActorEmail { get; set; }
    public string? TargetResource { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime TimestampUtc { get; set; }
    public string? DetailsJson { get; set; }
}

