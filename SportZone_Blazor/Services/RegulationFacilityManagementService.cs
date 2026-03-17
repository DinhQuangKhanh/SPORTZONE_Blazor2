using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IRegulationFacilityManagementService
{
    Task<IReadOnlyList<RegulationFacilityDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RegulationFacilityDto>> GetByFacilityIdAsync(int facId, CancellationToken cancellationToken = default);
    Task<RegulationFacilityDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<RegulationFacilityDto>> CreateAsync(RegulationFacilityDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<RegulationFacilityDto>> UpdateAsync(int id, RegulationFacilityDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class RegulationFacilityManagementService : IRegulationFacilityManagementService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<RegulationFacilityManagementService> _logger;

    public RegulationFacilityManagementService(HttpClient httpClient, ITokenStore tokenStore, ILogger<RegulationFacilityManagementService> logger)
    {
        _httpClient = httpClient;
        _tokenStore = tokenStore;
        _logger = logger;
    }

    public async Task<IReadOnlyList<RegulationFacilityDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "api/RegulationFacility");
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<List<RegulationFacilityDto>>(cancellationToken: cancellationToken);
            return result ?? new List<RegulationFacilityDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load regulations");
            throw;
        }
    }

    public async Task<IReadOnlyList<RegulationFacilityDto>> GetByFacilityIdAsync(int facId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/RegulationFacility/facility/{facId}");
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<List<RegulationFacilityDto>>(cancellationToken: cancellationToken);
            return result ?? new List<RegulationFacilityDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load regulations for facility {FacId}", facId);
            throw;
        }
    }

    public async Task<RegulationFacilityDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/RegulationFacility/{id}");
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;
            
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<RegulationFacilityDto>(cancellationToken: cancellationToken);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load regulation {Id}", id);
            throw;
        }
    }

    public async Task<CrudServiceResponse<RegulationFacilityDto>> CreateAsync(RegulationFacilityDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/RegulationFacility")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<RegulationCreateResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<RegulationFacilityDto>
                {
                    Success = true,
                    Data = result?.Data,
                    Message = result?.Message ?? "Tạo quy định thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<RegulationFacilityDto>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể tạo quy định. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create regulation");
            return new CrudServiceResponse<RegulationFacilityDto>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<RegulationFacilityDto>> UpdateAsync(int id, RegulationFacilityDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Put, $"api/RegulationFacility/{id}")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<RegulationUpdateResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<RegulationFacilityDto>
                {
                    Success = true,
                    Data = result?.Data,
                    Message = result?.Message ?? "Cập nhật quy định thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<RegulationFacilityDto>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể cập nhật quy định. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update regulation {Id}", id);
            return new CrudServiceResponse<RegulationFacilityDto>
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
            var request = new HttpRequestMessage(HttpMethod.Delete, $"api/RegulationFacility/{id}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<RegulationDeleteResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = result?.Message ?? "Xóa quy định thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể xóa quy định. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete regulation {Id}", id);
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

internal class RegulationCreateResponse
{
    public string? Message { get; set; }
    public RegulationFacilityDto? Data { get; set; }
}

internal class RegulationUpdateResponse
{
    public string? Message { get; set; }
    public RegulationFacilityDto? Data { get; set; }
}

internal class RegulationDeleteResponse
{
    public string? Message { get; set; }
}

