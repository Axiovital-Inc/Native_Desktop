using AxioVital.Desktop.Models.Contracts;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AxioVital.Desktop.Services;

public interface IAppointmentClientService
{
    Task<IReadOnlyList<AppointmentDto>> GetAppointmentsAsync(DateTime? fromUtc = null, DateTime? toUtc = null, string? department = null, Guid? patientId = null, CancellationToken cancellationToken = default);
    Task<AppointmentDto?> GetAppointmentByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResponse<AppointmentDto>> CreateAppointmentAsync(CreateAppointmentRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppointmentRescheduleRequestDto>> GetRescheduleRequestsAsync(string? status = null, CancellationToken cancellationToken = default);
    Task<ApiResponse<AppointmentDto>> RescheduleAppointmentAsync(Guid appointmentId, RescheduleAppointmentRequest request, CancellationToken cancellationToken = default);
}

public class AppointmentClientService : IAppointmentClientService
{
    private readonly IApiClient _apiClient;

    public AppointmentClientService(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IReadOnlyList<AppointmentDto>> GetAppointmentsAsync(DateTime? fromUtc = null, DateTime? toUtc = null, string? department = null, Guid? patientId = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var queryParams = new List<string>();
            if (fromUtc.HasValue)
                queryParams.Add($"from={Uri.EscapeDataString(fromUtc.Value.ToString("o"))}");
            if (toUtc.HasValue)
                queryParams.Add($"to={Uri.EscapeDataString(toUtc.Value.ToString("o"))}");
            if (!string.IsNullOrWhiteSpace(department))
                queryParams.Add($"department={Uri.EscapeDataString(department.Trim())}");
            if (patientId.HasValue)
                queryParams.Add($"patientId={patientId.Value}");

            var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : string.Empty;
            var endpoint = $"api/v1/appointments{queryString}";

            var result = await _apiClient.GetAsync<List<AppointmentDto>>(endpoint, cancellationToken);
            return result ?? (IReadOnlyList<AppointmentDto>)Array.Empty<AppointmentDto>();
        }
        catch
        {
            return Array.Empty<AppointmentDto>();
        }
    }

    public async Task<AppointmentDto?> GetAppointmentByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _apiClient.GetAsync<AppointmentDto>($"api/v1/appointments/{id}", cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<ApiResponse<AppointmentDto>> CreateAppointmentAsync(CreateAppointmentRequest request, CancellationToken cancellationToken = default)
    {
        return await _apiClient.PostWithResponseAsync<CreateAppointmentRequest, AppointmentDto>(
            "api/v1/appointments",
            request,
            cancellationToken);
    }

    public async Task<IReadOnlyList<AppointmentRescheduleRequestDto>> GetRescheduleRequestsAsync(string? status = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var endpoint = string.IsNullOrWhiteSpace(status)
                ? "api/v1/appointments/reschedule-requests"
                : $"api/v1/appointments/reschedule-requests?status={Uri.EscapeDataString(status.Trim())}";

            var result = await _apiClient.GetAsync<List<AppointmentRescheduleRequestDto>>(endpoint, cancellationToken);
            return result ?? (IReadOnlyList<AppointmentRescheduleRequestDto>)Array.Empty<AppointmentRescheduleRequestDto>();
        }
        catch
        {
            return Array.Empty<AppointmentRescheduleRequestDto>();
        }
    }

    public async Task<ApiResponse<AppointmentDto>> RescheduleAppointmentAsync(Guid appointmentId, RescheduleAppointmentRequest request, CancellationToken cancellationToken = default)
    {
        return await _apiClient.PatchWithResponseAsync<RescheduleAppointmentRequest, AppointmentDto>(
            $"api/v1/appointments/{appointmentId}/reschedule",
            request,
            cancellationToken);
    }
}

