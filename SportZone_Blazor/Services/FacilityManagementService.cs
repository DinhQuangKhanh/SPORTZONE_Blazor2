using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using SportZone_Blazor.Models;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SportZone_Blazor.Services;

public interface IFacilityManagementService
{
    Task<IReadOnlyList<FacilityDetailDto>> GetAllAsync(string? searchText = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FacilityDetailDto>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<FacilityDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<FacilityDto>> CreateAsync(FacilityDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<FacilityDto>> UpdateAsync(int id, FacilityUpdateDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class FacilityManagementService : IFacilityManagementService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<FacilityManagementService> _logger;

    public FacilityManagementService(HttpClient httpClient, ITokenStore tokenStore, ILogger<FacilityManagementService> logger)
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

    public async Task<IReadOnlyList<FacilityDetailDto>> GetAllAsync(string? searchText = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var endpoint = "api/Facility/with-details";
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                endpoint += $"?searchText={Uri.EscapeDataString(searchText)}";
            }

            var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var facilities = await response.Content.ReadFromJsonAsync<List<FacilityDetailDto>>(cancellationToken: cancellationToken);
            return facilities ?? new List<FacilityDetailDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load facilities");
            throw;
        }
    }

    public async Task<IReadOnlyList<FacilityDetailDto>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        try
        {
            // Use with-details endpoint and filter by userId client-side to get full FacilityDetailDto with FacId
            var request = new HttpRequestMessage(HttpMethod.Get, "api/Facility/with-details");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var allFacilities = await response.Content.ReadFromJsonAsync<List<FacilityDetailDto>>(cancellationToken: cancellationToken);
            
            // Filter by userId client-side
            return allFacilities?.Where(f => f.UserId == userId).ToList() ?? new List<FacilityDetailDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load facilities for user {UserId}", userId);
            throw;
        }
    }

    public async Task<FacilityDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Facility/{id}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            return await response.Content.ReadFromJsonAsync<FacilityDto>(cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load facility {Id}", id);
            throw;
        }
    }

    public async Task<CrudServiceResponse<FacilityDto>> CreateAsync(FacilityDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(dto.UserId.ToString()), "UserId");
            content.Add(new StringContent(dto.Name ?? string.Empty), "Name");
            
            if (dto.OpenTime.HasValue)
                content.Add(new StringContent(dto.OpenTime.Value.ToString("HH:mm")), "OpenTime");
            
            if (dto.CloseTime.HasValue)
                content.Add(new StringContent(dto.CloseTime.Value.ToString("HH:mm")), "CloseTime");
            
            if (!string.IsNullOrWhiteSpace(dto.Address))
                content.Add(new StringContent(dto.Address), "Address");
            
            if (!string.IsNullOrWhiteSpace(dto.Description))
                content.Add(new StringContent(dto.Description), "Description");
            
            if (!string.IsNullOrWhiteSpace(dto.Subdescription))
                content.Add(new StringContent(dto.Subdescription), "Subdescription");

            var request = new HttpRequestMessage(HttpMethod.Post, "api/Facility")
            {
                Content = content
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                // API returns: new { Message, Data }
                var jsonContent = await response.Content.ReadAsStringAsync(cancellationToken);
                var result = await response.Content.ReadFromJsonAsync<ApiCreateResponse<FacilityDto>>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<FacilityDto>
                {
                    Success = true,
                    Message = result?.Message ?? "Tạo cơ sở thành công",
                    Data = result?.Data
                };
            }

            // API might return ModelState for validation errors or { Message } / { error } for other errors
            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            string? errorMessage = null;
            
            try
            {
                var errorResponse = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(cancellationToken: cancellationToken);
                errorMessage = errorResponse?.Message ?? errorResponse?.Error;
            }
            catch
            {
                // If deserialization fails, try reading as simple message
                try
                {
                    var simpleError = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>(cancellationToken: cancellationToken);
                    errorMessage = simpleError?.ContainsKey("error") == true ? simpleError["error"]?.ToString() 
                                 : simpleError?.ContainsKey("Message") == true ? simpleError["Message"]?.ToString()
                                 : simpleError?.ContainsKey("message") == true ? simpleError["message"]?.ToString()
                                 : null;
                }
                catch
                {
                    errorMessage = errorText;
                }
            }
            
            return new CrudServiceResponse<FacilityDto>
            {
                Success = false,
                Message = errorMessage ?? $"Không thể tạo cơ sở. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create facility");
            return new CrudServiceResponse<FacilityDto>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<FacilityDto>> UpdateAsync(int id, FacilityUpdateDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(dto.UserId.ToString()), "UserId");
            
            if (!string.IsNullOrWhiteSpace(dto.Name))
                content.Add(new StringContent(dto.Name), "Name");
            
            if (dto.OpenTime.HasValue)
                content.Add(new StringContent(dto.OpenTime.Value.ToString("HH:mm")), "OpenTime");
            
            if (dto.CloseTime.HasValue)
                content.Add(new StringContent(dto.CloseTime.Value.ToString("HH:mm")), "CloseTime");
            
            if (!string.IsNullOrWhiteSpace(dto.Address))
                content.Add(new StringContent(dto.Address), "Address");
            
            if (!string.IsNullOrWhiteSpace(dto.Description))
                content.Add(new StringContent(dto.Description), "Description");
            
            if (!string.IsNullOrWhiteSpace(dto.Subdescription))
                content.Add(new StringContent(dto.Subdescription), "Subdescription");

            var request = new HttpRequestMessage(HttpMethod.Put, $"api/Facility/{id}")
            {
                Content = content
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ApiUpdateResponse<FacilityDto>>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<FacilityDto>
                {
                    Success = true,
                    Message = result?.Message ?? "Cập nhật cơ sở thành công",
                    Data = result?.Data
                };
            }

            // Handle error response - might be { Message } or { error } or ModelState
            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            string? errorMessage = null;
            
            try
            {
                var errorResponse = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(cancellationToken: cancellationToken);
                errorMessage = errorResponse?.Message ?? errorResponse?.Error;
            }
            catch
            {
                try
                {
                    var simpleError = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>(cancellationToken: cancellationToken);
                    errorMessage = simpleError?.ContainsKey("error") == true ? simpleError["error"]?.ToString() 
                                 : simpleError?.ContainsKey("Message") == true ? simpleError["Message"]?.ToString()
                                 : simpleError?.ContainsKey("message") == true ? simpleError["message"]?.ToString()
                                 : null;
                }
                catch
                {
                    errorMessage = errorText;
                }
            }
            
            return new CrudServiceResponse<FacilityDto>
            {
                Success = false,
                Message = errorMessage ?? $"Không thể cập nhật cơ sở. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update facility {Id}", id);
            return new CrudServiceResponse<FacilityDto>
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
            var request = new HttpRequestMessage(HttpMethod.Delete, $"api/Facility/{id}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ApiDeleteResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = result?.Message ?? "Xóa cơ sở thành công"
                };
            }

            // Handle error response
            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            string? errorMessage = null;
            
            try
            {
                var errorResponse = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(cancellationToken: cancellationToken);
                errorMessage = errorResponse?.Message ?? errorResponse?.Error;
            }
            catch
            {
                try
                {
                    var simpleError = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>(cancellationToken: cancellationToken);
                    errorMessage = simpleError?.ContainsKey("error") == true ? simpleError["error"]?.ToString() 
                                 : simpleError?.ContainsKey("Message") == true ? simpleError["Message"]?.ToString()
                                 : simpleError?.ContainsKey("message") == true ? simpleError["message"]?.ToString()
                                 : null;
                }
                catch
                {
                    errorMessage = errorText;
                }
            }
            
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = errorMessage ?? $"Không thể xóa cơ sở. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete facility {Id}", id);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }
}

// Helper models for API responses
public class ApiCreateResponse<T>
{
    public string? Message { get; set; }
    public T? Data { get; set; }
}

public class ApiUpdateResponse<T>
{
    public string? Message { get; set; }
    public T? Data { get; set; }
}

public class ApiDeleteResponse
{
    public string? Message { get; set; }
}

public class ApiErrorResponse
{
    public string? Message { get; set; }
    public string? Error { get; set; }
}

public class CrudServiceResponse<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
}

