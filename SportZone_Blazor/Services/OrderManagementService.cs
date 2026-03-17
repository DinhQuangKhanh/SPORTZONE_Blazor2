using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IOrderManagementService
{
    Task<OrderDetailByScheduleDTO?> GetOrderByIdAsync(int orderId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderServiceDTO>> GetOrderServicesAsync(int orderId, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<OrderServiceDTO>> AddServiceToOrderAsync(OrderServiceCreateDTO dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<OrderServiceDTO>> UpdateOrderServiceAsync(int orderServiceId, OrderServiceUpdateDTO dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> RemoveServiceFromOrderAsync(int orderServiceId, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> UpdateOrderPaymentStatusAsync(int orderId, int option, CancellationToken cancellationToken = default);
}

public class OrderManagementService : IOrderManagementService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<OrderManagementService> _logger;

    public OrderManagementService(HttpClient httpClient, ITokenStore tokenStore, ILogger<OrderManagementService> logger)
    {
        _httpClient = httpClient;
        _tokenStore = tokenStore;
        _logger = logger;
    }

    public async Task<OrderDetailByScheduleDTO?> GetOrderByIdAsync(int orderId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Order/{orderId}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<OrderDetailByScheduleDTO>(cancellationToken: cancellationToken);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load order {OrderId}", orderId);
            throw;
        }
    }

    public async Task<IReadOnlyList<OrderServiceDTO>> GetOrderServicesAsync(int orderId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Service/order/{orderId}/services");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<OrderServiceListResponse>(cancellationToken: cancellationToken);
            return result?.Data ?? new List<OrderServiceDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load order services for order {OrderId}", orderId);
            throw;
        }
    }

    public async Task<CrudServiceResponse<OrderServiceDTO>> AddServiceToOrderAsync(OrderServiceCreateDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/Service/order/add")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<OrderServiceCreateResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<OrderServiceDTO>
                {
                    Success = true,
                    Data = result?.Data,
                    Message = result?.Message ?? "Thêm dịch vụ vào đơn hàng thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<OrderServiceDTO>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể thêm dịch vụ. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add service to order");
            return new CrudServiceResponse<OrderServiceDTO>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<OrderServiceDTO>> UpdateOrderServiceAsync(int orderServiceId, OrderServiceUpdateDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Put, $"api/Service/order/{orderServiceId}/update/Service/Quantity")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<OrderServiceUpdateResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<OrderServiceDTO>
                {
                    Success = true,
                    Data = result?.Data,
                    Message = result?.Message ?? "Cập nhật dịch vụ thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<OrderServiceDTO>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể cập nhật dịch vụ. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update order service {OrderServiceId}", orderServiceId);
            return new CrudServiceResponse<OrderServiceDTO>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<string>> RemoveServiceFromOrderAsync(int orderServiceId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Delete, $"api/Service/order/{orderServiceId}/remove");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<OrderServiceDeleteResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = result?.Message ?? "Xóa dịch vụ khỏi đơn hàng thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể xóa dịch vụ. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to remove service from order {OrderServiceId}", orderServiceId);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<string>> UpdateOrderPaymentStatusAsync(int orderId, int option, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Put, $"api/Order/Order/{orderId}/Update/ContentPayment?option={option}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<OrderPaymentStatusResponse>(cancellationToken: cancellationToken);
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = result?.Message ?? "Cập nhật trạng thái thanh toán thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể cập nhật trạng thái thanh toán. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update order payment status {OrderId}", orderId);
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

internal class OrderServiceListResponse
{
    public bool Success { get; set; }
    public List<OrderServiceDTO>? Data { get; set; }
}

internal class OrderServiceCreateResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public OrderServiceDTO? Data { get; set; }
}

internal class OrderServiceUpdateResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public OrderServiceDTO? Data { get; set; }
}

internal class OrderServiceDeleteResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
}

internal class OrderPaymentStatusResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
}

