using AxioVital.Desktop.Models.Contracts;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AxioVital.Desktop.Services;

public interface ICarePathwayClientService
{
    Task<IReadOnlyList<CarePathwayCaseDto>> GetCarePathwayCasesAsync(string? status = null, string? modality = null, Guid? patientId = null, CancellationToken cancellationToken = default);
    Task<CarePathwayCaseDto?> GetCaseByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResponse<CarePathwayCaseDto>> CreateCaseAsync(CreateCarePathwayCaseRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<CarePathwayCaseDto>> UpdateCaseStatusAsync(Guid id, UpdateCarePathwayStatusRequest request, CancellationToken cancellationToken = default);
}

public class CarePathwayClientService : ICarePathwayClientService
{
    private readonly IApiClient _apiClient;

    public CarePathwayClientService(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IReadOnlyList<CarePathwayCaseDto>> GetCarePathwayCasesAsync(string? status = null, string? modality = null, Guid? patientId = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var queryParams = new List<string>();
            if (!string.IsNullOrWhiteSpace(status))
                queryParams.Add($"status={Uri.EscapeDataString(status.Trim())}");
            if (!string.IsNullOrWhiteSpace(modality))
                queryParams.Add($"modality={Uri.EscapeDataString(modality.Trim())}");
            if (patientId.HasValue)
                queryParams.Add($"patientId={patientId.Value}");

            var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : string.Empty;
            var endpoint = $"api/v1/clinical/pathways{queryString}";

            var result = await _apiClient.GetAsync<List<CarePathwayCaseDto>>(endpoint, cancellationToken);
            return result ?? (IReadOnlyList<CarePathwayCaseDto>)Array.Empty<CarePathwayCaseDto>();
        }
        catch
        {
            return Array.Empty<CarePathwayCaseDto>();
        }
    }

    public async Task<CarePathwayCaseDto?> GetCaseByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _apiClient.GetAsync<CarePathwayCaseDto>($"api/v1/clinical/pathways/{id}", cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<ApiResponse<CarePathwayCaseDto>> CreateCaseAsync(CreateCarePathwayCaseRequest request, CancellationToken cancellationToken = default)
    {
        return await _apiClient.PostWithResponseAsync<CreateCarePathwayCaseRequest, CarePathwayCaseDto>(
            "api/v1/clinical/pathways",
            request,
            cancellationToken);
    }

    public async Task<ApiResponse<CarePathwayCaseDto>> UpdateCaseStatusAsync(Guid id, UpdateCarePathwayStatusRequest request, CancellationToken cancellationToken = default)
    {
        return await _apiClient.PatchWithResponseAsync<UpdateCarePathwayStatusRequest, CarePathwayCaseDto>(
            $"api/v1/clinical/pathways/{id}/status",
            request,
            cancellationToken);
    }
}

