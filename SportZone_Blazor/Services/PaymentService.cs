using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SportZone_Blazor.Services;

public interface IPaymentService
{
    Task<PaymentResult> CalculateAndPayAsync(BookingCreateDTO bookingData, CancellationToken cancellationToken = default);
    Task<PaymentResult> BookCashAsync(BookingCreateDTO bookingData, CancellationToken cancellationToken = default);
}

public class PaymentService : IPaymentService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(HttpClient httpClient, ILogger<PaymentService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    // ---------- VNPay ----------
    public async Task<PaymentResult> CalculateAndPayAsync(BookingCreateDTO bookingData, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Creating payment URL for booking: {Title}", bookingData.Title);
            var response = await _httpClient.PostAsJsonAsync("api/Payment/calculate-and-pay", bookingData, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var jsonOptions = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                var result = await response.Content.ReadFromJsonAsync<PaymentResponse>(jsonOptions, cancellationToken);

                _logger.LogInformation("Payment URL created successfully. OrderId: {OrderId}, BookingId: {BookingId}",
                    result?.OrderId, result?.BookingId);

                return new PaymentResult
                {
                    Success = true,
                    PaymentUrl = result?.PaymentUrl,
                    OrderId = result?.OrderId,
                    BookingId = result?.BookingId,
                    TotalAmount = result?.TotalAmount ?? 0,
                    DepositAmount = result?.DepositAmount ?? 0,
                    Message = result?.Message ?? "Tạo URL thanh toán thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("Payment API returned error. Status: {StatusCode}, Response: {ErrorText}",
                response.StatusCode, errorText);

            string? errorMessage = null;
            try
            {
                var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var errorResponse = JsonSerializer.Deserialize<PaymentErrorResponse>(errorText, jsonOptions);
                errorMessage = errorResponse?.Error ?? errorResponse?.Message;
            }
            catch { errorMessage = errorText; }

            return new PaymentResult
            {
                Success = false,
                Message = errorMessage ?? $"Không thể tạo URL thanh toán. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create payment URL");
            return new PaymentResult { Success = false, Message = $"Lỗi: {ex.Message}" };
        }
    }

    // ---------- Tiền mặt ----------
    public async Task<PaymentResult> BookCashAsync(BookingCreateDTO bookingData, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Creating cash booking: {Title}", bookingData.Title);
            var response = await _httpClient.PostAsJsonAsync("api/Payment/cash-booking", bookingData, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var jsonOptions = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                var result = await response.Content.ReadFromJsonAsync<PaymentResponse>(jsonOptions, cancellationToken);

                _logger.LogInformation("Cash booking created. BookingId: {BookingId}", result?.BookingId);

                return new PaymentResult
                {
                    Success = true,
                    BookingId = result?.BookingId,
                    TotalAmount = result?.TotalAmount ?? 0,
                    Message = result?.Message ?? "Đặt sân thành công. Vui lòng thanh toán tiền mặt khi đến sân."
                };
            }

            var errorText2 = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("Cash booking API error. Status: {StatusCode}, Response: {ErrorText}",
                response.StatusCode, errorText2);

            string? cashErrorMessage = null;
            try
            {
                var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var errorResponse = JsonSerializer.Deserialize<PaymentErrorResponse>(errorText2, jsonOptions);
                cashErrorMessage = errorResponse?.Error ?? errorResponse?.Message;
            }
            catch { cashErrorMessage = errorText2; }

            return new PaymentResult
            {
                Success = false,
                Message = cashErrorMessage ?? $"Không thể đặt sân. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create cash booking");
            return new PaymentResult { Success = false, Message = $"Lỗi: {ex.Message}" };
        }
    }
}

public class PaymentResult
{
    public bool Success { get; set; }
    public string? PaymentUrl { get; set; }
    public string? OrderId { get; set; }
    public int? BookingId { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DepositAmount { get; set; }
    public string? Message { get; set; }
}

internal class PaymentResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("totalAmount")]
    public decimal TotalAmount { get; set; }

    [JsonPropertyName("depositAmount")]
    public decimal DepositAmount { get; set; }

    [JsonPropertyName("paymentUrl")]
    public string? PaymentUrl { get; set; }

    [JsonPropertyName("orderId")]
    public string? OrderId { get; set; }

    [JsonPropertyName("bookingId")]
    public int? BookingId { get; set; }

    [JsonPropertyName("expiresAt")]
    public DateTime? ExpiresAt { get; set; }
}

internal class PaymentErrorResponse
{
    public string? Error { get; set; }
    public string? Message { get; set; }
}
