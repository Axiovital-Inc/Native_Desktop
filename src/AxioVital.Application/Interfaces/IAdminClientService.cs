using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AxioVital.Application.Contracts;

namespace AxioVital.Application.Interfaces;

public interface IAdminClientService
{
    Task<IReadOnlyList<SecurityEventDto>> GetSecurityEventsAsync(int limit = 50, CancellationToken cancellationToken = default);
}
