using AxioVital.Desktop.Models.Contracts;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AxioVital.Desktop.Services;

public interface IQualityMeasureClientService
{
    Task<IReadOnlyList<QualityMeasureAttendanceDto>> GetAttendancesAsync(int limit = 100, int offset = 0, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AgeBandSummaryDto>> GetAgeBandSummaryAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<QualityMeasureAttendanceDto>> RecordAttendanceAsync(CreateQualityMeasureAttendanceRequest request, CancellationToken cancellationToken = default);
}

public class QualityMeasureClientService : IQualityMeasureClientService
{
    private readonly IApiClient _apiClient;

    public QualityMeasureClientService(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IReadOnlyList<QualityMeasureAttendanceDto>> GetAttendancesAsync(int limit = 100, int offset = 0, CancellationToken cancellationToken = default)
    {
        try
        {
            var endpoint = $"api/v1/clinical/quality-measures/attendances?limit={limit}&offset={offset}";
            var result = await _apiClient.GetAsync<List<QualityMeasureAttendanceDto>>(endpoint, cancellationToken);
            return result ?? (IReadOnlyList<QualityMeasureAttendanceDto>)Array.Empty<QualityMeasureAttendanceDto>();
        }
        catch
        {
            return Array.Empty<QualityMeasureAttendanceDto>();
        }
    }

    public async Task<IReadOnlyList<AgeBandSummaryDto>> GetAgeBandSummaryAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var endpoint = "api/v1/clinical/quality-measures/age-band-summary";
            var result = await _apiClient.GetAsync<List<AgeBandSummaryDto>>(endpoint, cancellationToken);
            return result ?? (IReadOnlyList<AgeBandSummaryDto>)Array.Empty<AgeBandSummaryDto>();
        }
        catch
        {
            return Array.Empty<AgeBandSummaryDto>();
        }
    }

    public async Task<ApiResponse<QualityMeasureAttendanceDto>> RecordAttendanceAsync(CreateQualityMeasureAttendanceRequest request, CancellationToken cancellationToken = default)
    {
        return await _apiClient.PostWithResponseAsync<CreateQualityMeasureAttendanceRequest, QualityMeasureAttendanceDto>(
            "api/v1/clinical/quality-measures/attendances",
            request,
            cancellationToken);
    }
}

