using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AxioVital.Application.Contracts;

namespace AxioVital.Application.Interfaces;

public interface IDocumentClientService
{
    Task<IReadOnlyList<DocumentDto>> GetDocumentsAsync(Guid? patientId = null, string? category = null, string? search = null, CancellationToken cancellationToken = default);
    Task<DocumentDto?> UploadDocumentAsync(string filePath, string? category = null, string? description = null, string? tags = null, Guid? patientId = null, CancellationToken cancellationToken = default);
    Task<byte[]?> DownloadDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);
    Task<string?> GetPreviewUrlAsync(Guid documentId, CancellationToken cancellationToken = default);
    Task<bool> DeleteDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);
}
