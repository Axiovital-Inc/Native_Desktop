using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using AxioVital.Application.Contracts;
using AxioVital.Application.Interfaces;

namespace AxioVital.Infrastructure.Services;

/// <summary>
/// Authoritative client service for communicating with AxioVital API document & file endpoints.
/// </summary>
public class DocumentClientService : IDocumentClientService
{
    private readonly IApiClient _apiClient;

    public DocumentClientService(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IReadOnlyList<DocumentDto>> GetDocumentsAsync(
        Guid? patientId = null,
        string? category = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var queryParams = new List<string>();
            if (patientId.HasValue)
                queryParams.Add($"patientId={patientId.Value}");
            if (!string.IsNullOrWhiteSpace(category) && !string.Equals(category, "All", StringComparison.OrdinalIgnoreCase))
                queryParams.Add($"category={Uri.EscapeDataString(category)}");
            if (!string.IsNullOrWhiteSpace(search))
                queryParams.Add($"search={Uri.EscapeDataString(search.Trim())}");

            var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : string.Empty;
            var endpoint = $"api/documents{queryString}";

            var result = await _apiClient.GetAsync<List<DocumentDto>>(endpoint, cancellationToken);
            return result ?? (IReadOnlyList<DocumentDto>)Array.Empty<DocumentDto>();
        }
        catch
        {
            return Array.Empty<DocumentDto>();
        }
    }

    public async Task<DocumentDto?> UploadDocumentAsync(
        string filePath,
        string? category = null,
        string? description = null,
        string? tags = null,
        Guid? patientId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(filePath)) return null;

            using var content = new MultipartFormDataContent();
            var fileBytes = await File.ReadAllBytesAsync(filePath, cancellationToken);
            var fileContent = new ByteArrayContent(fileBytes);

            var fileName = Path.GetFileName(filePath);
            var ext = Path.GetExtension(filePath).ToLowerInvariant();
            var contentType = ext switch
            {
                ".pdf" => "application/pdf",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".dcm" => "application/dicom",
                ".txt" => "text/plain",
                ".csv" => "text/csv",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                _ => "application/octet-stream"
            };

            fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            content.Add(fileContent, "file", fileName);

            if (!string.IsNullOrWhiteSpace(category))
                content.Add(new StringContent(category), "category");
            if (!string.IsNullOrWhiteSpace(description))
                content.Add(new StringContent(description), "description");
            if (!string.IsNullOrWhiteSpace(tags))
                content.Add(new StringContent(tags), "tags");
            if (patientId.HasValue)
                content.Add(new StringContent(patientId.Value.ToString()), "patientId");

            return await _apiClient.PostMultipartAsync<DocumentDto>("api/documents/upload", content, cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<byte[]?> DownloadDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _apiClient.GetByteArrayAsync($"api/documents/{documentId}/download", cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<string?> GetPreviewUrlAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        try
        {
            var res = await _apiClient.GetAsync<Dictionary<string, string>>($"api/documents/{documentId}/preview", cancellationToken);
            if (res != null && res.TryGetValue("previewUrl", out var url))
            {
                return url;
            }
            return null;
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> DeleteDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _apiClient.DeleteAsync($"api/documents/{documentId}", cancellationToken);
        }
        catch
        {
            return false;
        }
    }
}

