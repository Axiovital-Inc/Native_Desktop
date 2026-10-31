using AxioVital.Desktop.Models.Contracts;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace AxioVital.Desktop.Services;

/// <summary>
/// Client service for communicating with the AxioVital API patient management endpoints.
/// </summary>
public interface IPatientClientService
{
    Task<IReadOnlyList<PatientDto>> GetPatientsAsync(string? search = null, int limit = 100, CancellationToken cancellationToken = default);
    Task<PatientDto?> GetPatientByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PatientDto?> CreatePatientAsync(PatientCreateRequest request, CancellationToken cancellationToken = default);
    Task<PatientDto?> UpdatePatientAsync(Guid id, PatientUpdateRequest request, CancellationToken cancellationToken = default);
}

public class PatientClientService : IPatientClientService
{
    private readonly IApiClient _apiClient;

    public PatientClientService(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IReadOnlyList<PatientDto>> GetPatientsAsync(string? search = null, int limit = 100, CancellationToken cancellationToken = default)
    {
        try
        {
            var endpoint = string.IsNullOrWhiteSpace(search)
                ? $"api/v1/patients?limit={limit}"
                : $"api/v1/patients?search={Uri.EscapeDataString(search.Trim())}&limit={limit}";

            var result = await _apiClient.GetAsync<List<PatientDto>>(endpoint, cancellationToken);
            return result ?? (IReadOnlyList<PatientDto>)Array.Empty<PatientDto>();
        }
        catch
        {
            return Array.Empty<PatientDto>();
        }
    }

    public async Task<PatientDto?> GetPatientByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _apiClient.GetAsync<PatientDto>($"api/v1/patients/{id}", cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<PatientDto?> CreatePatientAsync(PatientCreateRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _apiClient.PostAsync<PatientCreateRequest, PatientDto>("api/v1/patients", request, cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<PatientDto?> UpdatePatientAsync(Guid id, PatientUpdateRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _apiClient.PatchAsync<PatientUpdateRequest, PatientDto>($"api/v1/patients/{id}", request, cancellationToken);
        }
        catch
        {
            return null;
        }
    }
}
