using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IStaffManagementService
{
    Task<IReadOnlyList<StaffDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StaffDto>> GetByFieldOwnerIdAsync(int fieldOwnerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StaffDto>> GetByFacilityIdAsync(int facilityId, CancellationToken cancellationToken = default);
    Task<StaffDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<StaffDto>> CreateAsync(RegisterDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<StaffDto>> UpdateAsync(int id, UpdateStaffDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class StaffManagementService : IStaffManagementService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<StaffManagementService> _logger;

    public StaffManagementService(HttpClient httpClient, ITokenStore tokenStore, ILogger<StaffManagementService> logger)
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

    public async Task<IReadOnlyList<StaffDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "api/Staff/GetAll");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            // API returns: { success, message, data }
            var result = await response.Content.ReadFromJsonAsync<StaffListResponse>(cancellationToken: cancellationToken);
            return result?.Data ?? new List<StaffDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load staff members");
            throw;
        }
    }

    public async Task<IReadOnlyList<StaffDto>> GetByFieldOwnerIdAsync(int fieldOwnerId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Staff/field-owner/{fieldOwnerId}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            // API returns: ServiceResponse<List<StaffDto>>
            var result = await response.Content.ReadFromJsonAsync<ServiceResponse<List<StaffDto>>>(cancellationToken: cancellationToken);
            return result?.Data ?? new List<StaffDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load staff for field owner {FieldOwnerId}", fieldOwnerId);
            throw;
        }
    }

    public async Task<IReadOnlyList<StaffDto>> GetByFacilityIdAsync(int facilityId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Staff/by-facility/{facilityId}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            // API returns: { success, message, data }
            var result = await response.Content.ReadFromJsonAsync<StaffListResponse>(cancellationToken: cancellationToken);
            return result?.Data ?? new List<StaffDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load staff for facility {FacilityId}", facilityId);
            throw;
        }
    }

    public async Task<StaffDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Staff/{id}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            // API returns: { success, message, data }
            var result = await response.Content.ReadFromJsonAsync<StaffDetailResponse>(cancellationToken: cancellationToken);
            return result?.Data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load staff {Id}", id);
            throw;
        }
    }

    public async Task<CrudServiceResponse<StaffDto>> CreateAsync(RegisterDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(dto.RoleName), "RoleName");
            content.Add(new StringContent(dto.Name), "Name");
            content.Add(new StringContent(dto.Phone), "Phone");
            content.Add(new StringContent(dto.Email), "Email");
            content.Add(new StringContent(dto.Password), "Password");
            content.Add(new StringContent(dto.ConfirmPassword), "ConfirmPassword");
            
            if (dto.Dob.HasValue)
                content.Add(new StringContent(dto.Dob.Value.ToString("yyyy-MM-dd")), "Dob");
            
            if (dto.FacId.HasValue)
                content.Add(new StringContent(dto.FacId.Value.ToString()), "FacId");
            
            if (dto.StartTime.HasValue)
                content.Add(new StringContent(dto.StartTime.Value.ToString("yyyy-MM-dd")), "StartTime");
            
            if (dto.EndTime.HasValue)
                content.Add(new StringContent(dto.EndTime.Value.ToString("yyyy-MM-dd")), "EndTime");

            // Staff creation uses api/Register endpoint (no auth required)
            var request = new HttpRequestMessage(HttpMethod.Post, "api/Register")
            {
                Content = content
            };
            // Note: Register endpoint doesn't require auth token
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                // API returns: { message } on success
                var result = await response.Content.ReadFromJsonAsync<RegisterResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<StaffDto>
                {
                    Success = true,
                    Message = result?.Message ?? "Tạo nhân viên thành công"
                };
            }

            // API returns: { error } on failure
            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            string? errorMessage = null;
            
            try
            {
                var errorResponse = await response.Content.ReadFromJsonAsync<RegisterErrorResponse>(cancellationToken: cancellationToken);
                errorMessage = errorResponse?.Error ?? errorResponse?.Message;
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
            
            return new CrudServiceResponse<StaffDto>
            {
                Success = false,
                Message = errorMessage ?? $"Không thể tạo nhân viên. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create staff");
            return new CrudServiceResponse<StaffDto>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<StaffDto>> UpdateAsync(int id, UpdateStaffDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            
            if (!string.IsNullOrWhiteSpace(dto.Email))
                content.Add(new StringContent(dto.Email), "Email");
            
            if (!string.IsNullOrWhiteSpace(dto.Name))
                content.Add(new StringContent(dto.Name), "Name");
            
            if (!string.IsNullOrWhiteSpace(dto.Phone))
                content.Add(new StringContent(dto.Phone), "Phone");
            
            if (!string.IsNullOrWhiteSpace(dto.Status))
                content.Add(new StringContent(dto.Status), "Status");
            
            if (dto.Dob.HasValue)
                content.Add(new StringContent(dto.Dob.Value.ToString("yyyy-MM-dd")), "Dob");
            
            if (dto.FacId.HasValue)
                content.Add(new StringContent(dto.FacId.Value.ToString()), "FacId");
            
            if (dto.StartTime.HasValue)
                content.Add(new StringContent(dto.StartTime.Value.ToString("yyyy-MM-dd")), "StartTime");
            
            if (dto.EndTime.HasValue)
                content.Add(new StringContent(dto.EndTime.Value.ToString("yyyy-MM-dd")), "EndTime");
            
            content.Add(new StringContent(dto.RemoveImage.ToString()), "RemoveImage");

            var request = new HttpRequestMessage(HttpMethod.Put, $"api/Staff/{id}")
            {
                Content = content
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                // API returns: { success, message }
                var result = await response.Content.ReadFromJsonAsync<StaffUpdateResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<StaffDto>
                {
                    Success = true,
                    Message = result?.Message ?? "Cập nhật nhân viên thành công"
                };
            }

            // Handle error response - API may return ModelState validation errors
            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            string? errorMessage = null;
            
            try
            {
                // Try to parse as ModelState error format: { success, message, errors }
                var errorObj = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
                
                if (errorObj.TryGetProperty("message", out var messageProp))
                {
                    errorMessage = messageProp.GetString();
                }
                
                if (errorObj.TryGetProperty("error", out var errorProp))
                {
                    errorMessage = errorProp.GetString() ?? errorMessage;
                }
                
                // Check for ModelState errors array
                if (errorObj.TryGetProperty("errors", out var errorsProp) && errorsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    var errors = new List<string>();
                    foreach (var error in errorsProp.EnumerateArray())
                    {
                        if (error.ValueKind == System.Text.Json.JsonValueKind.String)
                        {
                            errors.Add(error.GetString() ?? "");
                        }
                    }
                    
                    if (errors.Count > 0)
                    {
                        errorMessage = string.Join("; ", errors);
                    }
                }
            }
            catch
            {
                try
                {
                    var errorResponse = await response.Content.ReadFromJsonAsync<StaffErrorResponse>(cancellationToken: cancellationToken);
                    errorMessage = errorResponse?.Error ?? errorResponse?.Message;
                }
                catch
                {
                    errorMessage = errorText;
                }
            }
            
            return new CrudServiceResponse<StaffDto>
            {
                Success = false,
                Message = errorMessage ?? $"Không thể cập nhật nhân viên. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update staff {Id}", id);
            return new CrudServiceResponse<StaffDto>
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
            var request = new HttpRequestMessage(HttpMethod.Delete, $"api/Staff/{id}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                // API returns: { success, message }
                var result = await response.Content.ReadFromJsonAsync<StaffDeleteResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = result?.Message ?? "Xóa nhân viên thành công"
                };
            }

            // Handle error response
            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            string? errorMessage = null;
            
            try
            {
                var errorObj = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
                
                if (errorObj.TryGetProperty("message", out var messageProp))
                {
                    errorMessage = messageProp.GetString();
                }
                
                if (errorObj.TryGetProperty("error", out var errorProp))
                {
                    errorMessage = errorProp.GetString() ?? errorMessage;
                }
            }
            catch
            {
                try
                {
                    var errorResponse = await response.Content.ReadFromJsonAsync<StaffErrorResponse>(cancellationToken: cancellationToken);
                    errorMessage = errorResponse?.Error ?? errorResponse?.Message;
                }
                catch
                {
                    errorMessage = errorText;
                }
            }
            
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = errorMessage ?? $"Không thể xóa nhân viên. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete staff {Id}", id);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }
}

// Helper models for API responses
public class StaffListResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public List<StaffDto>? Data { get; set; }
}

public class StaffDetailResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public StaffDto? Data { get; set; }
}

public class RegisterResponse
{
    public string? Message { get; set; }
}

public class RegisterErrorResponse
{
    public string? Error { get; set; }
    public string? Message { get; set; }
}

public class StaffUpdateResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
}

public class StaffDeleteResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
}

public class StaffErrorResponse
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public string? Message { get; set; }
}
