using AxioVital.Desktop.Models.Contracts;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AxioVital.Desktop.Services;

/// <summary>
/// Client service for communicating with the AxioVital API administrator and security endpoints.
/// </summary>
public interface IAdminClientService
{
    Task<IReadOnlyList<SecurityEventDto>> GetSecurityEventsAsync(int limit = 50, CancellationToken cancellationToken = default);
}

public class AdminClientService : IAdminClientService
{
    private readonly IApiClient _apiClient;

    public AdminClientService(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IReadOnlyList<SecurityEventDto>> GetSecurityEventsAsync(int limit = 50, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _apiClient.GetAsync<List<SecurityEventDto>>($"api/v1/admin/security-events?limit={limit}", cancellationToken);
            return result ?? (IReadOnlyList<SecurityEventDto>)Array.Empty<SecurityEventDto>();
        }
        catch
        {
            return Array.Empty<SecurityEventDto>();
        }
    }
}

