using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IFieldBookingScheduleManagementService
{
    Task<CrudServiceResponse<string>> GenerateSchedulesAsync(FieldBookingScheduleGenerateDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> UpdateGeneratedSchedulesAsync(FieldBookingScheduleUpdateGenerateDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> DeleteGeneratedSchedulesAsync(FieldBookingScheduleDeleteGenerateDto dto, CancellationToken cancellationToken = default);
}

public class FieldBookingScheduleManagementService : IFieldBookingScheduleManagementService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<FieldBookingScheduleManagementService> _logger;

    public FieldBookingScheduleManagementService(HttpClient httpClient, ITokenStore tokenStore, ILogger<FieldBookingScheduleManagementService> logger)
    {
        _httpClient = httpClient;
        _tokenStore = tokenStore;
        _logger = logger;
    }

    public async Task<CrudServiceResponse<string>> GenerateSchedulesAsync(FieldBookingScheduleGenerateDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/FieldBookingSchedule/generate")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ScheduleGenerationResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = result?.Message ?? "Tạo lịch đặt sân thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể tạo lịch đặt sân. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate schedules");
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<string>> UpdateGeneratedSchedulesAsync(FieldBookingScheduleUpdateGenerateDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Put, "api/FieldBookingSchedule/update-generate")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ScheduleGenerationResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = result?.Message ?? "Cập nhật lịch đặt sân thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể cập nhật lịch đặt sân. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update schedules");
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<string>> DeleteGeneratedSchedulesAsync(FieldBookingScheduleDeleteGenerateDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Delete, "api/FieldBookingSchedule/delete-generate")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ScheduleGenerationResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = result?.Message ?? "Xóa lịch đặt sân thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể xóa lịch đặt sân. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete schedules");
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

internal class ScheduleGenerationResponse
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;
}

