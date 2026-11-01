using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AxioVital.Desktop.Services;

/// <summary>
/// Represents a structured API response containing status, payload, and sanitized error details.
/// </summary>
/// <typeparam name="T">The type of payload data.</typeparam>
public class ApiResponse<T>
{
    public bool IsSuccess { get; set; }
    public int StatusCode { get; set; }
    public T? Data { get; set; }
    public string? ErrorMessage { get; set; }
    public IDictionary<string, string[]>? ValidationErrors { get; set; }

    public static ApiResponse<T> Success(T data, int statusCode = 200) =>
        new() { IsSuccess = true, StatusCode = statusCode, Data = data };

    public static ApiResponse<T> Failure(int statusCode, string errorMessage, IDictionary<string, string[]>? validationErrors = null) =>
        new() { IsSuccess = false, StatusCode = statusCode, ErrorMessage = errorMessage, ValidationErrors = validationErrors };
}

/// <summary>
/// Exception thrown when an API operation fails with an HTTP status code and clinical error information.
/// </summary>
public class ApiException : Exception
{
    public int StatusCode { get; }
    public IDictionary<string, string[]>? ValidationErrors { get; }

    public ApiException(int statusCode, string message, IDictionary<string, string[]>? validationErrors = null)
        : base(message)
    {
        StatusCode = statusCode;
        ValidationErrors = validationErrors;
    }
}

/// <summary>
/// HTTP API client abstraction for communicating with AxioVital.Api backend.
/// </summary>
public interface IApiClient
{
    event EventHandler? UnauthorizedResponseReceived;
    Uri? BaseAddress { get; }

    // Standard methods (backward compatible)
    Task<TResponse?> GetAsync<TResponse>(string endpoint, CancellationToken cancellationToken = default);
    Task<TResponse?> PostAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default);
    Task<TResponse?> PostAsync<TResponse>(string endpoint, CancellationToken cancellationToken = default);
    Task<TResponse?> PatchAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default);
    Task<TResponse?> PutAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default);
    Task<TResponse?> PostMultipartAsync<TResponse>(string endpoint, MultipartFormDataContent content, CancellationToken cancellationToken = default);
    Task<byte[]?> GetByteArrayAsync(string endpoint, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string endpoint, CancellationToken cancellationToken = default);
    Task<TResponse?> DeleteAsync<TResponse>(string endpoint, CancellationToken cancellationToken = default);

    // Enriched response methods preserving status code & validation errors
    Task<ApiResponse<TResponse>> GetWithResponseAsync<TResponse>(string endpoint, CancellationToken cancellationToken = default);
    Task<ApiResponse<TResponse>> PostWithResponseAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<TResponse>> PatchWithResponseAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<TResponse>> PutWithResponseAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteWithResponseAsync(string endpoint, CancellationToken cancellationToken = default);

    void SetAuthToken(string token);
    void ClearAuthToken();
}

public class ApiClient : IApiClient
{
    private readonly HttpClient _httpClient;
    public event EventHandler? UnauthorizedResponseReceived;

    public Uri? BaseAddress => _httpClient.BaseAddress;

    public ApiClient(IHttpClientFactory httpClientFactory)
    {
        _httpClient = httpClientFactory.CreateClient("AxioVitalApi");
    }

    public void SetAuthToken(string token)
    {
        _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
    }

    public void ClearAuthToken()
    {
        _httpClient.DefaultRequestHeaders.Authorization = null;
    }

    // ──────────────────────────── Enriched Response Methods ────────────────────────────

    public async Task<ApiResponse<TResponse>> GetWithResponseAsync<TResponse>(string endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync(endpoint, cancellationToken);
            return await HandleResponseAsync<TResponse>(response, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            return ApiResponse<TResponse>.Failure(0, $"Network connectivity error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ApiResponse<TResponse>.Failure(0, $"Request error: {ex.Message}");
        }
    }

    public async Task<ApiResponse<TResponse>> PostWithResponseAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(endpoint, request, cancellationToken);
            return await HandleResponseAsync<TResponse>(response, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            return ApiResponse<TResponse>.Failure(0, $"Network connectivity error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ApiResponse<TResponse>.Failure(0, $"Request error: {ex.Message}");
        }
    }

    public async Task<ApiResponse<TResponse>> PatchWithResponseAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var json = JsonSerializer.Serialize(request);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PatchAsync(endpoint, content, cancellationToken);
            return await HandleResponseAsync<TResponse>(response, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            return ApiResponse<TResponse>.Failure(0, $"Network connectivity error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ApiResponse<TResponse>.Failure(0, $"Request error: {ex.Message}");
        }
    }

    public async Task<ApiResponse<TResponse>> PutWithResponseAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PutAsJsonAsync(endpoint, request, cancellationToken);
            return await HandleResponseAsync<TResponse>(response, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            return ApiResponse<TResponse>.Failure(0, $"Network connectivity error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ApiResponse<TResponse>.Failure(0, $"Request error: {ex.Message}");
        }
    }

    public async Task<ApiResponse<bool>> DeleteWithResponseAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.DeleteAsync(endpoint, cancellationToken);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                UnauthorizedResponseReceived?.Invoke(this, EventArgs.Empty);
                return ApiResponse<bool>.Failure((int)response.StatusCode, "Authentication session expired or invalid credentials.");
            }

            if (response.IsSuccessStatusCode)
            {
                return ApiResponse<bool>.Success(true, (int)response.StatusCode);
            }

            var (errorMessage, validationErrors) = await ParseErrorDetailsAsync(response, cancellationToken);
            return ApiResponse<bool>.Failure((int)response.StatusCode, errorMessage, validationErrors);
        }
        catch (HttpRequestException ex)
        {
            return ApiResponse<bool>.Failure(0, $"Network connectivity error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.Failure(0, $"Request error: {ex.Message}");
        }
    }

    private async Task<ApiResponse<TResponse>> HandleResponseAsync<TResponse>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var statusCode = (int)response.StatusCode;

        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            UnauthorizedResponseReceived?.Invoke(this, EventArgs.Empty);
            return ApiResponse<TResponse>.Failure(statusCode, "Authentication session expired or invalid credentials.");
        }

        if (response.IsSuccessStatusCode)
        {
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
            {
                return ApiResponse<TResponse>.Success(default!, statusCode);
            }

            var data = await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: cancellationToken);
            return ApiResponse<TResponse>.Success(data!, statusCode);
        }

        var (errorMessage, validationErrors) = await ParseErrorDetailsAsync(response, cancellationToken);
        return ApiResponse<TResponse>.Failure(statusCode, errorMessage, validationErrors);
    }

    private static async Task<(string ErrorMessage, IDictionary<string, string[]>? ValidationErrors)> ParseErrorDetailsAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var statusCode = (int)response.StatusCode;
        string defaultMessage = statusCode switch
        {
            400 => "The submitted clinical data failed validation.",
            403 => "Access forbidden: you do not have permission to perform this clinical action.",
            404 => "The requested clinical record was not found.",
            409 => "A conflict occurred with an existing clinical record.",
            _ => "An unexpected error occurred on the clinical server. Please contact technical support."
        };

        try
        {
            var rawContent = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(rawContent))
            {
                return (defaultMessage, null);
            }

            using var doc = JsonDocument.Parse(rawContent);
            var root = doc.RootElement;

            string? detail = null;
            if (root.TryGetProperty("detail", out var detailProp) && detailProp.ValueKind == JsonValueKind.String)
            {
                detail = detailProp.GetString();
            }
            else if (root.TryGetProperty("message", out var msgProp) && msgProp.ValueKind == JsonValueKind.String)
            {
                detail = msgProp.GetString();
            }
            else if (root.TryGetProperty("title", out var titleProp) && titleProp.ValueKind == JsonValueKind.String)
            {
                detail = titleProp.GetString();
            }

            IDictionary<string, string[]>? validationErrors = null;
            if (root.TryGetProperty("errors", out var errorsProp) && errorsProp.ValueKind == JsonValueKind.Object)
            {
                var dict = new Dictionary<string, string[]>();
                foreach (var prop in errorsProp.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.Array)
                    {
                        dict[prop.Name] = prop.Value.EnumerateArray()
                            .Select(e => e.GetString() ?? string.Empty)
                            .Where(s => !string.IsNullOrEmpty(s))
                            .ToArray();
                    }
                }
                if (dict.Count > 0)
                {
                    validationErrors = dict;
                }
            }

            // Sanitize against technical stack traces
            if (!string.IsNullOrWhiteSpace(detail))
            {
                if (detail.Contains("System.ThrowHelper") || detail.Contains("at AxioVital.") || detail.Contains("Npgsql."))
                {
                    detail = defaultMessage;
                }
            }

            return (detail ?? defaultMessage, validationErrors);
        }
        catch
        {
            return (defaultMessage, null);
        }
    }

    // ──────────────────────────── Backward Compatible Methods ────────────────────────────

    public async Task<TResponse?> GetAsync<TResponse>(string endpoint, CancellationToken cancellationToken = default)
    {
        var res = await GetWithResponseAsync<TResponse>(endpoint, cancellationToken);
        return res.IsSuccess ? res.Data : default;
    }

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
    {
        var res = await PostWithResponseAsync<TRequest, TResponse>(endpoint, request, cancellationToken);
        return res.IsSuccess ? res.Data : default;
    }

    public async Task<TResponse?> PostAsync<TResponse>(string endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            using var emptyContent = new StringContent(string.Empty, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(endpoint, emptyContent, cancellationToken);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                UnauthorizedResponseReceived?.Invoke(this, EventArgs.Empty);
                return default;
            }
            if (!response.IsSuccessStatusCode) return default;
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return default;
            return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw;
        }
        catch
        {
            return default;
        }
    }

    public async Task<TResponse?> PatchAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
    {
        var res = await PatchWithResponseAsync<TRequest, TResponse>(endpoint, request, cancellationToken);
        return res.IsSuccess ? res.Data : default;
    }

    public async Task<TResponse?> PutAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
    {
        var res = await PutWithResponseAsync<TRequest, TResponse>(endpoint, request, cancellationToken);
        return res.IsSuccess ? res.Data : default;
    }

    public async Task<TResponse?> PostMultipartAsync<TResponse>(string endpoint, MultipartFormDataContent content, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PostAsync(endpoint, content, cancellationToken);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                UnauthorizedResponseReceived?.Invoke(this, EventArgs.Empty);
                return default;
            }
            if (!response.IsSuccessStatusCode) return default;
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return default;
            return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw;
        }
        catch
        {
            return default;
        }
    }

    public async Task<byte[]?> GetByteArrayAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync(endpoint, cancellationToken);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                UnauthorizedResponseReceived?.Invoke(this, EventArgs.Empty);
                return null;
            }
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadAsByteArrayAsync(cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> DeleteAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        var res = await DeleteWithResponseAsync(endpoint, cancellationToken);
        return res.IsSuccess;
    }

    public async Task<TResponse?> DeleteAsync<TResponse>(string endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.DeleteAsync(endpoint, cancellationToken);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                UnauthorizedResponseReceived?.Invoke(this, EventArgs.Empty);
                return default;
            }
            if (!response.IsSuccessStatusCode) return default;
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return default;
            return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw;
        }
        catch
        {
            return default;
        }
    }
}
