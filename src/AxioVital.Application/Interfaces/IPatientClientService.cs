using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AxioVital.Application.Contracts;

namespace AxioVital.Application.Interfaces;

public interface IPatientClientService
{
    Task<IReadOnlyList<PatientDto>> GetPatientsAsync(string? search = null, int limit = 100, CancellationToken cancellationToken = default);
    Task<PatientDto?> GetPatientByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PatientDto?> CreatePatientAsync(PatientCreateRequest request, CancellationToken cancellationToken = default);
    Task<PatientDto?> UpdatePatientAsync(Guid id, PatientUpdateRequest request, CancellationToken cancellationToken = default);
}
