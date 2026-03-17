using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using SportZone_Blazor.Models;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IRegulationSystemManagementService
{
    Task<IReadOnlyList<RegulationSystemModel>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<RegulationSystemModel?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RegulationSystemModel>> SearchAsync(string text, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<RegulationSystemModel>> CreateAsync(RegulationSystemDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<RegulationSystemModel>> UpdateAsync(int id, RegulationSystemDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class RegulationSystemManagementService : IRegulationSystemManagementService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<RegulationSystemManagementService> _logger;

    public RegulationSystemManagementService(HttpClient httpClient, ITokenStore tokenStore, ILogger<RegulationSystemManagementService> logger)
    {
        _httpClient = httpClient;
        _tokenStore = tokenStore;
        _logger = logger;
    }

    private async Task AttachTokenAsync(HttpRequestMessage request)
    {
        var token = await _tokenStore.GetTokenAsync();
        if (!string.IsNullOrWhiteSpace(token?.AccessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        }
    }

    public async Task<IReadOnlyList<RegulationSystemModel>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "api/RegulationSystem");
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<List<RegulationSystemModel>>(cancellationToken: cancellationToken);
            return result ?? new List<RegulationSystemModel>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load system regulations");
            throw;
        }
    }

    public async Task<RegulationSystemModel?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/RegulationSystem/{id}");
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;
            
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<RegulationSystemModel>(cancellationToken: cancellationToken);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load system regulation {Id}", id);
            throw;
        }
    }

    public async Task<IReadOnlyList<RegulationSystemModel>> SearchAsync(string text, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/RegulationSystem/search/{Uri.EscapeDataString(text)}");
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<List<RegulationSystemModel>>(cancellationToken: cancellationToken);
            return result ?? new List<RegulationSystemModel>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to search system regulations");
            throw;
        }
    }

    public async Task<CrudServiceResponse<RegulationSystemModel>> CreateAsync(RegulationSystemDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/RegulationSystem")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<RegulationSystemCreateResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<RegulationSystemModel>
                {
                    Success = true,
                    Data = result?.Data,
                    Message = result?.Message ?? "Tạo quy định hệ thống thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<RegulationSystemModel>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể tạo quy định hệ thống. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create system regulation");
            return new CrudServiceResponse<RegulationSystemModel>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<RegulationSystemModel>> UpdateAsync(int id, RegulationSystemDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Put, $"api/RegulationSystem/{id}")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<RegulationSystemUpdateResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<RegulationSystemModel>
                {
                    Success = true,
                    Data = result?.Data,
                    Message = result?.Message ?? "Cập nhật quy định hệ thống thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<RegulationSystemModel>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể cập nhật quy định hệ thống. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update system regulation {Id}", id);
            return new CrudServiceResponse<RegulationSystemModel>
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
            var request = new HttpRequestMessage(HttpMethod.Delete, $"api/RegulationSystem/{id}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<RegulationSystemDeleteResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = result?.Message ?? "Xóa quy định hệ thống thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể xóa quy định hệ thống. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete system regulation {Id}", id);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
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

internal class RegulationSystemCreateResponse
{
    public string? Message { get; set; }
    public RegulationSystemModel? Data { get; set; }
}

internal class RegulationSystemUpdateResponse
{
    public string? Message { get; set; }
    public RegulationSystemModel? Data { get; set; }
}

internal class RegulationSystemDeleteResponse
{
    public string? Message { get; set; }
}

