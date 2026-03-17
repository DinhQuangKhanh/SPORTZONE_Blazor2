using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IFieldBookingScheduleService
{
    Task<IReadOnlyList<FieldScheduleDTO>> GetSchedulesByFacilityAndDateAsync(int facilityId, DateOnly date, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FieldScheduleDTO>> GetSchedulesByFieldIdAsync(int fieldId, CancellationToken cancellationToken = default);
}

public class FieldBookingScheduleService : IFieldBookingScheduleService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<FieldBookingScheduleService> _logger;

    public FieldBookingScheduleService(HttpClient httpClient, ITokenStore tokenStore, ILogger<FieldBookingScheduleService> logger)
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

    public async Task<IReadOnlyList<FieldScheduleDTO>> GetSchedulesByFacilityAndDateAsync(int facilityId, DateOnly date, CancellationToken cancellationToken = default)
    {
        try
        {
            var dateStr = date.ToString("yyyy-MM-dd");
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/FieldBookingSchedule/facility/{facilityId}/date/{dateStr}");
            await AttachTokenAsync(request);
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return new List<FieldScheduleDTO>();

            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<FieldScheduleByDateResponse>(cancellationToken: cancellationToken);
            
            if (result?.Success == true && result.Data != null)
            {
                var schedules = new List<FieldScheduleDTO>();
                
                // Flatten the nested structure: Fields -> Schedules
                foreach (var field in result.Data.Fields ?? new List<FieldWithSchedulesDto>())
                {
                    foreach (var schedule in field.Schedules ?? new List<ScheduleDto>())
                    {
                        schedules.Add(new FieldScheduleDTO
                        {
                            ScheduleId = schedule.ScheduleId,
                            FieldId = field.FieldId,
                            FieldName = field.FieldName,
                            BookingId = schedule.BookingId,
                            BookingTitle = schedule.Booking?.Title,
                            StartTime = schedule.StartTime,
                            EndTime = schedule.EndTime,
                            Date = result.Data.Date,
                            Notes = schedule.Notes,
                            Status = schedule.Status,
                            Price = schedule.Price,
                            GuestName = schedule.Booking?.GuestName,
                            GuestPhone = schedule.Booking?.GuestPhone
                        });
                    }
                }
                
                return schedules;
            }

            return new List<FieldScheduleDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load schedules for facility {FacilityId} on date {Date}", facilityId, date);
            throw;
        }
    }

    public async Task<IReadOnlyList<FieldScheduleDTO>> GetSchedulesByFieldIdAsync(int fieldId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Field/{fieldId}/schedule");
            await AttachTokenAsync(request);
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<FieldScheduleListResponse>(cancellationToken: cancellationToken);
            return result?.Data ?? new List<FieldScheduleDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load schedules for field {FieldId}", fieldId);
            throw;
        }
    }
}

internal class FieldScheduleByDateResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public FieldScheduleByDateData? Data { get; set; }
}

internal class FieldScheduleByDateData
{
    public int FacilityId { get; set; }
    public string? FacilityName { get; set; }
    public DateOnly Date { get; set; }
    public List<FieldWithSchedulesDto>? Fields { get; set; }
}

internal class FieldWithSchedulesDto
{
    public int FieldId { get; set; }
    public string? FieldName { get; set; }
    public string? Description { get; set; }
    public bool? IsBookingEnable { get; set; }
    public List<ScheduleDto>? Schedules { get; set; }
}

internal class ScheduleDto
{
    public int ScheduleId { get; set; }
    public int? BookingId { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public string? Notes { get; set; }
    public string? Status { get; set; }
    public decimal? Price { get; set; }
    public BookingDto? Booking { get; set; }
}

internal class BookingDto
{
    public int BookingId { get; set; }
    public string? Title { get; set; }
    public string? GuestName { get; set; }
    public string? GuestPhone { get; set; }
    public string? Status { get; set; }
    public string? StatusPayment { get; set; }
}

internal class FieldScheduleListResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public List<FieldScheduleDTO>? Data { get; set; }
    public int? Count { get; set; }
}

