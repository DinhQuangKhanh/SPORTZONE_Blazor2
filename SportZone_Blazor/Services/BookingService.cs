using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IBookingService
{
    Task<BookingDetailDTO?> GetBookingDetailAsync(int bookingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookingResponseDTO>> GetUserBookingsAsync(int userId, CancellationToken cancellationToken = default);
}

public class BookingService : IBookingService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<BookingService> _logger;

    public BookingService(HttpClient httpClient, ITokenStore tokenStore, ILogger<BookingService> logger)
    {
        _httpClient = httpClient;
        _tokenStore = tokenStore;
        _logger = logger;
    }

    public async Task<BookingDetailDTO?> GetBookingDetailAsync(int bookingId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Booking/GetBookingById/{bookingId}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;
            
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<BookingDetailResponse>(cancellationToken: cancellationToken);
            return result?.Data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load booking {BookingId}", bookingId);
            throw;
        }
    }

    public async Task<IReadOnlyList<BookingResponseDTO>> GetUserBookingsAsync(int userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Booking/user/{userId}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return new List<BookingResponseDTO>();
            
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<BookingListResponse>(cancellationToken: cancellationToken);
            return result?.Data ?? new List<BookingResponseDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load bookings for user {UserId}", userId);
            throw;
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
}

internal class BookingDetailResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public BookingDetailDTO? Data { get; set; }
}

internal class BookingListResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public List<BookingResponseDTO>? Data { get; set; }
    public int? Count { get; set; }
}

