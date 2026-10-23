using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AxioVital.Desktop.Models.Contracts;

namespace AxioVital.Desktop.Services;

/// <summary>
/// Client service for communicating with the AxioVital API documents endpoints.
/// </summary>
public interface IDocumentClientService
{
    Task<IReadOnlyList<DocumentDto>> GetDocumentsAsync(Guid? patientId = null, string? category = null, string? search = null, CancellationToken cancellationToken = default);
    Task<DocumentDto?> UploadDocumentAsync(string filePath, string? category = null, string? description = null, string? tags = null, Guid? patientId = null, CancellationToken cancellationToken = default);
    Task<byte[]?> DownloadDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);
    Task<string?> GetPreviewUrlAsync(Guid documentId, CancellationToken cancellationToken = default);
    Task<bool> DeleteDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);
}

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

            using var form = new MultipartFormDataContent();
            var fileName = Path.GetFileName(filePath);
            var fileBytes = await File.ReadAllBytesAsync(filePath, cancellationToken);
            var fileContent = new ByteArrayContent(fileBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(GetMimeType(Path.GetExtension(fileName)));
            form.Add(fileContent, "file", fileName);

            if (!string.IsNullOrWhiteSpace(category))
                form.Add(new StringContent(category), "Category");

            if (!string.IsNullOrWhiteSpace(description))
                form.Add(new StringContent(description), "Description");

            if (!string.IsNullOrWhiteSpace(tags))
                form.Add(new StringContent(tags), "Tags");

            if (patientId.HasValue)
                form.Add(new StringContent(patientId.Value.ToString()), "PatientId");

            return await _apiClient.PostMultipartAsync<DocumentDto>("api/documents/upload", form, cancellationToken);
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
            var res = await _apiClient.GetAsync<JsonElement>($"api/documents/{documentId}/preview", cancellationToken);
            if (res.ValueKind == JsonValueKind.Object && res.TryGetProperty("previewUrl", out var prop))
            {
                return prop.GetString();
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

    private static string GetMimeType(string extension) => extension.ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".doc" => "application/msword",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ".xls" => "application/vnd.ms-excel",
        ".csv" => "text/csv",
        ".dcm" or ".dicom" => "application/dicom",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".txt" => "text/plain",
        ".zip" => "application/zip",
        _ => "application/octet-stream"
    };
}
