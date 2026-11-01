using AxioVital.Desktop.Models.Contracts;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AxioVital.Desktop.Services;

public interface IBedClientService
{
    Task<IReadOnlyList<BedDto>> GetBedsAsync(string? department = null, string? ward = null, string? status = null, CancellationToken cancellationToken = default);
    Task<BedDto?> GetBedByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResponse<BedTransferDto>> TransferBedAsync(CreateBedTransferRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BedTransferDto>> GetTransfersByPatientIdAsync(Guid patientId, CancellationToken cancellationToken = default);
}

public class BedClientService : IBedClientService
{
    private readonly IApiClient _apiClient;

    public BedClientService(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IReadOnlyList<BedDto>> GetBedsAsync(string? department = null, string? ward = null, string? status = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var queryParams = new List<string>();
            if (!string.IsNullOrWhiteSpace(department))
                queryParams.Add($"department={Uri.EscapeDataString(department.Trim())}");
            if (!string.IsNullOrWhiteSpace(ward))
                queryParams.Add($"ward={Uri.EscapeDataString(ward.Trim())}");
            if (!string.IsNullOrWhiteSpace(status))
                queryParams.Add($"status={Uri.EscapeDataString(status.Trim())}");

            var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : string.Empty;
            var endpoint = $"api/v1/beds{queryString}";

            var result = await _apiClient.GetAsync<List<BedDto>>(endpoint, cancellationToken);
            return result ?? (IReadOnlyList<BedDto>)Array.Empty<BedDto>();
        }
        catch
        {
            return Array.Empty<BedDto>();
        }
    }

    public async Task<BedDto?> GetBedByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _apiClient.GetAsync<BedDto>($"api/v1/beds/{id}", cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<ApiResponse<BedTransferDto>> TransferBedAsync(CreateBedTransferRequest request, CancellationToken cancellationToken = default)
    {
        return await _apiClient.PostWithResponseAsync<CreateBedTransferRequest, BedTransferDto>(
            "api/v1/beds/transfers",
            request,
            cancellationToken);
    }

    public async Task<IReadOnlyList<BedTransferDto>> GetTransfersByPatientIdAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _apiClient.GetAsync<List<BedTransferDto>>($"api/v1/beds/transfers/patient/{patientId}", cancellationToken);
            return result ?? (IReadOnlyList<BedTransferDto>)Array.Empty<BedTransferDto>();
        }
        catch
        {
            return Array.Empty<BedTransferDto>();
        }
    }
}

