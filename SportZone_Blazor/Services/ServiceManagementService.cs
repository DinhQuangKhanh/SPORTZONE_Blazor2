using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SportZone_Blazor.Services;

public interface IServiceManagementService
{
    Task<IReadOnlyList<ServiceDTO>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ServiceDTO>> GetByFacilityAsync(int facilityId, CancellationToken cancellationToken = default);
    Task<ServiceDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<ServiceDTO>> CreateAsync(CreateServiceDTO dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<ServiceDTO>> UpdateAsync(int id, UpdateServiceDTO dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class ServiceManagementService : IServiceManagementService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<ServiceManagementService> _logger;

    public ServiceManagementService(HttpClient httpClient, ITokenStore tokenStore, ILogger<ServiceManagementService> logger)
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

    public async Task<IReadOnlyList<ServiceDTO>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "api/Service/GetAllService");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<ServiceApiResponse<List<ServiceDTO>>>(cancellationToken: cancellationToken);
            return result?.Data ?? new List<ServiceDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load services");
            throw;
        }
    }

    public async Task<IReadOnlyList<ServiceDTO>> GetByFacilityAsync(int facilityId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Service/facility/{facilityId}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<ServiceApiResponse<List<ServiceDTO>>>(cancellationToken: cancellationToken);
            return result?.Data ?? new List<ServiceDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load services for facility {FacilityId}", facilityId);
            throw;
        }
    }

    public async Task<ServiceDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Service/GetServiceById/{id}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<ServiceApiResponse<ServiceDTO>>(cancellationToken: cancellationToken);
            return result?.Data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load service {Id}", id);
            throw;
        }
    }

    public async Task<CrudServiceResponse<ServiceDTO>> CreateAsync(CreateServiceDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(dto.FacId.ToString()), "FacId");
            content.Add(new StringContent(dto.ServiceName), "ServiceName");
            content.Add(new StringContent(dto.Price.ToString()), "Price");
            content.Add(new StringContent(dto.Status), "Status");
            
            if (!string.IsNullOrWhiteSpace(dto.Description))
                content.Add(new StringContent(dto.Description), "Description");

            var request = new HttpRequestMessage(HttpMethod.Post, "api/Service/Add/Service")
            {
                Content = content
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ServiceApiResponse<ServiceDTO>>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<ServiceDTO>
                {
                    Success = result?.Success ?? true,
                    Message = result?.Message ?? "Tạo dịch vụ thành công",
                    Data = result?.Data
                };
            }

            var errorResponse = await response.Content.ReadFromJsonAsync<ServiceApiResponse<ServiceDTO>>(cancellationToken: cancellationToken);
            return new CrudServiceResponse<ServiceDTO>
            {
                Success = false,
                Message = errorResponse?.Message ?? "Không thể tạo dịch vụ"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create service");
            return new CrudServiceResponse<ServiceDTO>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<ServiceDTO>> UpdateAsync(int id, UpdateServiceDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            
            if (dto.FacId.HasValue)
                content.Add(new StringContent(dto.FacId.Value.ToString()), "FacId");
            
            if (!string.IsNullOrWhiteSpace(dto.ServiceName))
                content.Add(new StringContent(dto.ServiceName), "ServiceName");
            
            if (dto.Price.HasValue)
                content.Add(new StringContent(dto.Price.Value.ToString()), "Price");
            
            if (!string.IsNullOrWhiteSpace(dto.Status))
                content.Add(new StringContent(dto.Status), "Status");
            
            if (!string.IsNullOrWhiteSpace(dto.Description))
                content.Add(new StringContent(dto.Description), "Description");
            
            content.Add(new StringContent(dto.RemoveImage.ToString()), "RemoveImage");

            var request = new HttpRequestMessage(HttpMethod.Put, $"api/Service/UpdateService/{id}")
            {
                Content = content
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ServiceApiResponse<ServiceDTO>>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<ServiceDTO>
                {
                    Success = result?.Success ?? true,
                    Message = result?.Message ?? "Cập nhật dịch vụ thành công",
                    Data = result?.Data
                };
            }

            var errorResponse = await response.Content.ReadFromJsonAsync<ServiceApiResponse<ServiceDTO>>(cancellationToken: cancellationToken);
            return new CrudServiceResponse<ServiceDTO>
            {
                Success = false,
                Message = errorResponse?.Message ?? "Không thể cập nhật dịch vụ"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update service {Id}", id);
            return new CrudServiceResponse<ServiceDTO>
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
            var request = new HttpRequestMessage(HttpMethod.Delete, $"api/Service/DeleteService/{id}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ServiceApiResponse<object>>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<string>
                {
                    Success = result?.Success ?? true,
                    Message = result?.Message ?? "Xóa dịch vụ thành công"
                };
            }

            var errorResponse = await response.Content.ReadFromJsonAsync<ServiceApiResponse<object>>(cancellationToken: cancellationToken);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = errorResponse?.Message ?? "Không thể xóa dịch vụ"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete service {Id}", id);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }
}

public class ServiceApiResponse<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
    public int Count { get; set; }
}

