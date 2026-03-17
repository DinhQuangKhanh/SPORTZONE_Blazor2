using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IDiscountManagementService
{
    Task<IReadOnlyList<DiscountDTO>> GetByFacilityIdAsync(int facId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DiscountDTO>> GetActiveByFacilityAsync(int facId, CancellationToken cancellationToken = default);
    Task<DiscountDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<DiscountDTO>> CreateAsync(DiscountDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<DiscountDTO>> UpdateAsync(int id, DiscountDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class DiscountManagementService : IDiscountManagementService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<DiscountManagementService> _logger;

    public DiscountManagementService(HttpClient httpClient, ITokenStore tokenStore, ILogger<DiscountManagementService> logger)
    {
        _httpClient = httpClient;
        _tokenStore = tokenStore;
        _logger = logger;
    }

    public async Task<IReadOnlyList<DiscountDTO>> GetByFacilityIdAsync(int facId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Discount/facility/{facId}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<List<DiscountDTO>>(cancellationToken: cancellationToken);
            return result ?? new List<DiscountDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load discounts for facility {FacId}", facId);
            throw;
        }
    }

    public async Task<IReadOnlyList<DiscountDTO>> GetActiveByFacilityAsync(int facId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Discount/active/facility/{facId}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<List<DiscountDTO>>(cancellationToken: cancellationToken);
            return result ?? new List<DiscountDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load active discounts for facility {FacId}", facId);
            throw;
        }
    }

    public async Task<DiscountDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Discount/{id}");
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<DiscountDTO>(cancellationToken: cancellationToken);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load discount {Id}", id);
            throw;
        }
    }

    public async Task<CrudServiceResponse<DiscountDTO>> CreateAsync(DiscountDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/Discount")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<DiscountCreateResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<DiscountDTO>
                {
                    Success = true,
                    Data = result?.Data,
                    Message = result?.Message ?? "Tạo khuyến mãi thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<DiscountDTO>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể tạo khuyến mãi. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create discount");
            return new CrudServiceResponse<DiscountDTO>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<DiscountDTO>> UpdateAsync(int id, DiscountDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Put, $"api/Discount/{id}")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<DiscountUpdateResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<DiscountDTO>
                {
                    Success = true,
                    Data = result?.Data,
                    Message = result?.Message ?? "Cập nhật khuyến mãi thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<DiscountDTO>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể cập nhật khuyến mãi. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update discount {Id}", id);
            return new CrudServiceResponse<DiscountDTO>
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
            var request = new HttpRequestMessage(HttpMethod.Delete, $"api/Discount/{id}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<DiscountDeleteResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = result?.Message ?? "Xóa khuyến mãi thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể xóa khuyến mãi. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete discount {Id}", id);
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

internal class DiscountCreateResponse
{
    public string? Message { get; set; }
    public DiscountDTO? Data { get; set; }
}

internal class DiscountUpdateResponse
{
    public string? Message { get; set; }
    public DiscountDTO? Data { get; set; }
}

internal class DiscountDeleteResponse
{
    public string? Message { get; set; }
}

