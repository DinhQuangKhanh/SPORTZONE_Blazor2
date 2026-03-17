using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IFieldManagementService
{
    Task<IReadOnlyList<FieldResponseDTO>> GetAllAsync(string? search = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FieldResponseDTO>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<FieldResponseDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<FieldResponseDTO>> CreateAsync(FieldCreateDTO dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<FieldResponseDTO>> UpdateAsync(int id, FieldUpdateDTO dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class FieldManagementService : IFieldManagementService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<FieldManagementService> _logger;

    public FieldManagementService(HttpClient httpClient, ITokenStore tokenStore, ILogger<FieldManagementService> logger)
    {
        _httpClient = httpClient;
        _tokenStore = tokenStore;
        _logger = logger;
    }

    public async Task<IReadOnlyList<FieldResponseDTO>> GetAllAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var endpoint = string.IsNullOrWhiteSpace(search) 
                ? "api/Field" 
                : $"api/Field/GetAllFields/Search/?search={Uri.EscapeDataString(search)}";
            
            var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<FieldListResponse>(cancellationToken: cancellationToken);
            return result?.Data ?? new List<FieldResponseDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load fields");
            throw;
        }
    }

    public async Task<IReadOnlyList<FieldResponseDTO>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Field/user/{userId}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<FieldListResponse>(cancellationToken: cancellationToken);
            return result?.Data ?? new List<FieldResponseDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load fields for user {UserId}", userId);
            throw;
        }
    }

    public async Task<FieldResponseDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Field/{id}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;
            
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<FieldDetailResponse>(cancellationToken: cancellationToken);
            return result?.Data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load field {Id}", id);
            throw;
        }
    }

    public async Task<CrudServiceResponse<FieldResponseDTO>> CreateAsync(FieldCreateDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/Field/Create-Field")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<FieldCreateResponse>(cancellationToken: cancellationToken);
                var field = await GetByIdAsync(result?.Data?.FieldId ?? 0, cancellationToken);
                return new CrudServiceResponse<FieldResponseDTO>
                {
                    Success = true,
                    Data = field,
                    Message = result?.Message ?? "Tạo sân thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<FieldResponseDTO>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể tạo sân. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create field");
            return new CrudServiceResponse<FieldResponseDTO>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<FieldResponseDTO>> UpdateAsync(int id, FieldUpdateDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Put, $"api/Field/{id}")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<FieldUpdateResponse>(cancellationToken: cancellationToken);
                var field = await GetByIdAsync(id, cancellationToken);
                return new CrudServiceResponse<FieldResponseDTO>
                {
                    Success = true,
                    Data = field,
                    Message = result?.Message ?? "Cập nhật sân thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<FieldResponseDTO>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể cập nhật sân. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update field {Id}", id);
            return new CrudServiceResponse<FieldResponseDTO>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<string>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Delete, $"api/Field/{id}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<FieldDeleteResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = result?.Message ?? "Xóa sân thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể xóa sân. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete field {Id}", id);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    private async Task AttachTokenAsync(HttpRequestMessage request)
    {
        var token = await _tokenStore.GetTokenAsync();
        if (!string.IsNullOrWhiteSpace(token?.AccessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        }
    }

    private static string? ParseError(string errorText)
    {
        try
        {
            var errorResponse = JsonSerializer.Deserialize<Dictionary<string, object>>(errorText, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (errorResponse?.ContainsKey("message") == true)
                return errorResponse["message"]?.ToString();
            if (errorResponse?.ContainsKey("Message") == true)
                return errorResponse["Message"]?.ToString();
            if (errorResponse?.ContainsKey("errors") == true)
            {
                var errors = errorResponse["errors"];
                if (errors is JsonElement errorsElement && errorsElement.ValueKind == JsonValueKind.Array)
                {
                    var errorList = new List<string>();
                    foreach (var error in errorsElement.EnumerateArray())
                    {
                        errorList.Add(error.ToString());
                    }
                    return string.Join(", ", errorList);
                }
            }
        }
        catch { }
        return errorText.Length > 200 ? errorText.Substring(0, 200) : errorText;
    }
}

internal class FieldCreateResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public FieldCreateData? Data { get; set; }
}

internal class FieldCreateData
{
    public int FieldId { get; set; }
    public string? FieldName { get; set; }
    public int FacId { get; set; }
    public int CategoryId { get; set; }
    public string? Description { get; set; }
}

internal class FieldUpdateResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public int? FieldId { get; set; }
}

internal class FieldDeleteResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public int? FieldId { get; set; }
}
