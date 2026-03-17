using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IFieldPricingManagementService
{
    Task<IReadOnlyList<FieldPricingDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FieldPricingDto>> GetByFieldIdAsync(int fieldId, CancellationToken cancellationToken = default);
    Task<FieldPricingDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<FieldPricingDto>> CreateAsync(FieldPricingCreateDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<FieldPricingDto>> UpdateAsync(int id, FieldPricingUpdateDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class FieldPricingManagementService : IFieldPricingManagementService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<FieldPricingManagementService> _logger;

    public FieldPricingManagementService(HttpClient httpClient, ITokenStore tokenStore, ILogger<FieldPricingManagementService> logger)
    {
        _httpClient = httpClient;
        _tokenStore = tokenStore;
        _logger = logger;
    }

    public async Task<IReadOnlyList<FieldPricingDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "api/FieldPricing");
            // No auth required for GET
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<FieldPricingListResponse>(cancellationToken: cancellationToken);
            return result?.Data?.Select(p => new FieldPricingDto
            {
                PricingId = p.Id,
                FieldId = p.FieldId,
                StartTime = TimeOnly.Parse(p.StartTime),
                EndTime = TimeOnly.Parse(p.EndTime),
                Price = p.Price
            }).ToList() ?? new List<FieldPricingDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load field pricings");
            throw;
        }
    }

    public async Task<IReadOnlyList<FieldPricingDto>> GetByFieldIdAsync(int fieldId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/FieldPricing/byField/{fieldId}");
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<FieldPricingListResponse>(cancellationToken: cancellationToken);
            return result?.Data?.Select(p => new FieldPricingDto
            {
                PricingId = p.Id,
                FieldId = p.FieldId,
                StartTime = TimeOnly.Parse(p.StartTime),
                EndTime = TimeOnly.Parse(p.EndTime),
                Price = p.Price
            }).ToList() ?? new List<FieldPricingDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load field pricings for field {FieldId}", fieldId);
            throw;
        }
    }

    public async Task<FieldPricingDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/FieldPricing/{id}");
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<FieldPricingDetailResponse>(cancellationToken: cancellationToken);
            if (result?.Data == null) return null;
            
            return new FieldPricingDto
            {
                PricingId = result.Data.Id,
                FieldId = result.Data.FieldId,
                StartTime = TimeOnly.Parse(result.Data.StartTime),
                EndTime = TimeOnly.Parse(result.Data.EndTime),
                Price = result.Data.Price
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load field pricing {Id}", id);
            throw;
        }
    }

    public async Task<CrudServiceResponse<FieldPricingDto>> CreateAsync(FieldPricingCreateDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/FieldPricing")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var created = await response.Content.ReadFromJsonAsync<FieldPricingDto>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<FieldPricingDto>
                {
                    Success = true,
                    Data = created,
                    Message = "Tạo bảng giá thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<FieldPricingDto>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể tạo bảng giá. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create field pricing");
            return new CrudServiceResponse<FieldPricingDto>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<FieldPricingDto>> UpdateAsync(int id, FieldPricingUpdateDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Put, $"api/FieldPricing/{id}")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var updated = await response.Content.ReadFromJsonAsync<FieldPricingDto>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<FieldPricingDto>
                {
                    Success = true,
                    Data = updated,
                    Message = "Cập nhật bảng giá thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<FieldPricingDto>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể cập nhật bảng giá. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update field pricing {Id}", id);
            return new CrudServiceResponse<FieldPricingDto>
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
            var request = new HttpRequestMessage(HttpMethod.Delete, $"api/FieldPricing/{id}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = "Xóa bảng giá thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể xóa bảng giá. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete field pricing {Id}", id);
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
        }
        catch { }
        return errorText.Length > 200 ? errorText.Substring(0, 200) : errorText;
    }
}

internal class FieldPricingListResponse
{
    public bool Success { get; set; }
    public List<FieldPricingApiDto>? Data { get; set; }
}

internal class FieldPricingDetailResponse
{
    public bool Success { get; set; }
    public FieldPricingApiDto? Data { get; set; }
}

internal class FieldPricingApiDto
{
    public int Id { get; set; }
    public int FieldId { get; set; }
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public decimal Price { get; set; }
}

