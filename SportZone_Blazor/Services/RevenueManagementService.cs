using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IRevenueManagementService
{
    Task<RevenueData?> GetTotalRevenueAsync(int ownerId, DateTime? startDate = null, DateTime? endDate = null, int? facilityId = null, CancellationToken cancellationToken = default);
    Task<RevenueData?> GetMonthlyRevenueAsync(int ownerId, DateTime? startDate = null, DateTime? endDate = null, int? facilityId = null, CancellationToken cancellationToken = default);
    Task<RevenueData?> GetYearlyRevenueAsync(int ownerId, DateTime? startDate = null, DateTime? endDate = null, int? facilityId = null, CancellationToken cancellationToken = default);
    Task<RevenueData?> GetFacilityRevenueAsync(int ownerId, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default);
}

public class RevenueManagementService : IRevenueManagementService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<RevenueManagementService> _logger;

    public RevenueManagementService(HttpClient httpClient, ITokenStore tokenStore, ILogger<RevenueManagementService> logger)
    {
        _httpClient = httpClient;
        _tokenStore = tokenStore;
        _logger = logger;
    }

    public async Task<RevenueData?> GetTotalRevenueAsync(int ownerId, DateTime? startDate = null, DateTime? endDate = null, int? facilityId = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var queryParams = new List<string>();
            if (startDate.HasValue)
                queryParams.Add($"startDate={startDate.Value:yyyy-MM-dd}");
            if (endDate.HasValue)
                queryParams.Add($"endDate={endDate.Value:yyyy-MM-dd}");
            if (facilityId.HasValue)
                queryParams.Add($"facilityId={facilityId.Value}");
            
            var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "";
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Order/Owner/{ownerId}/TotalRevenue{queryString}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<RevenueResponse>(cancellationToken: cancellationToken);
            return result?.Data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load total revenue for owner {OwnerId}", ownerId);
            throw;
        }
    }

    public async Task<RevenueData?> GetMonthlyRevenueAsync(int ownerId, DateTime? startDate = null, DateTime? endDate = null, int? facilityId = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var queryParams = new List<string>();
            if (startDate.HasValue)
                queryParams.Add($"startDate={startDate.Value:yyyy-MM-dd}");
            if (endDate.HasValue)
                queryParams.Add($"endDate={endDate.Value:yyyy-MM-dd}");
            if (facilityId.HasValue)
                queryParams.Add($"facilityId={facilityId.Value}");
            
            var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "";
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Order/owner/{ownerId}/monthlyRevenue{queryString}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<RevenueResponse>(cancellationToken: cancellationToken);
            return result?.Data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load monthly revenue for owner {OwnerId}", ownerId);
            throw;
        }
    }

    public async Task<RevenueData?> GetYearlyRevenueAsync(int ownerId, DateTime? startDate = null, DateTime? endDate = null, int? facilityId = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var queryParams = new List<string>();
            if (startDate.HasValue)
                queryParams.Add($"startDate={startDate.Value:yyyy-MM-dd}");
            if (endDate.HasValue)
                queryParams.Add($"endDate={endDate.Value:yyyy-MM-dd}");
            if (facilityId.HasValue)
                queryParams.Add($"facilityId={facilityId.Value}");
            
            var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "";
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Order/owner/{ownerId}/yearlyRevenue{queryString}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<RevenueResponse>(cancellationToken: cancellationToken);
            return result?.Data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load yearly revenue for owner {OwnerId}", ownerId);
            throw;
        }
    }

    public async Task<RevenueData?> GetFacilityRevenueAsync(int ownerId, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var queryParams = new List<string>();
            if (startDate.HasValue)
                queryParams.Add($"startDate={startDate.Value:yyyy-MM-dd}");
            if (endDate.HasValue)
                queryParams.Add($"endDate={endDate.Value:yyyy-MM-dd}");
            
            var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "";
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/Order/owner/{ownerId}/facility-revenue{queryString}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<RevenueResponse>(cancellationToken: cancellationToken);
            return result?.Data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load facility revenue for owner {OwnerId}", ownerId);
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

public class RevenueData
{
    public int? OwnerId { get; set; }
    public string? OwnerName { get; set; }
    public decimal? TotalRevenue { get; set; }
    public decimal? TotalFieldRevenue { get; set; }
    public decimal? TotalServiceRevenue { get; set; }
    public int? TotalOrders { get; set; }
    public List<MonthlyRevenueItem> MonthlyRevenue { get; set; } = new();
    public List<MonthlyRevenueItem>? YearlyRevenue { get; set; }
    public List<FacilityRevenueItem>? Facilities { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}

public class MonthlyRevenueItem
{
    public string? Month { get; set; }
    public string? Period { get; set; }
    public decimal Revenue { get; set; }
}

public class FacilityRevenueItem
{
    public int? FacId { get; set; }
    public string? FacilityName { get; set; }
    public decimal? Revenue { get; set; }
}

internal class RevenueResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public RevenueData? Data { get; set; }
}

