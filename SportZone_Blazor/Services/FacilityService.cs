using Microsoft.Extensions.Logging;
using SportZone_Blazor.Models;

namespace SportZone_Blazor.Services;

public interface IFacilityService
{
    Task<IReadOnlyList<FacilityDetailModel>> GetFacilitiesAsync(string? searchText = null, CancellationToken cancellationToken = default);
    Task<FacilityDetailModel?> GetFacilityAsync(int facilityId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetCategoryNamesForFacilityAsync(int facilityId, CancellationToken cancellationToken = default);
    Task<FacilityAdminModel?> GetFacilityManagementAsync(int facilityId, CancellationToken cancellationToken = default);
}

public class FacilityService(IApiClient apiClient, ILogger<FacilityService> logger) : IFacilityService
{
    private readonly IApiClient _apiClient = apiClient;
    private readonly ILogger<FacilityService> _logger = logger;
    private IReadOnlyList<FacilityDetailModel>? _cachedFacilities;
    private DateTimeOffset _cacheTime;

    public async Task<IReadOnlyList<FacilityDetailModel>> GetFacilitiesAsync(string? searchText = null, CancellationToken cancellationToken = default)
    {
        if (_cachedFacilities is not null && DateTimeOffset.UtcNow - _cacheTime < TimeSpan.FromMinutes(5) && string.IsNullOrWhiteSpace(searchText))
        {
            return _cachedFacilities;
        }

        var endpoint = "api/Facility/with-details";
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            endpoint += $"?searchText={Uri.EscapeDataString(searchText)}";
        }

        try
        {
            var facilities = await _apiClient.GetAsync<List<FacilityDetailModel>>(endpoint, cancellationToken) ?? new List<FacilityDetailModel>();

            if (string.IsNullOrWhiteSpace(searchText))
            {
                _cachedFacilities = facilities;
                _cacheTime = DateTimeOffset.UtcNow;
            }

            return facilities;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to load facilities from API");
            throw;
        }
    }

    public async Task<FacilityDetailModel?> GetFacilityAsync(int facilityId, CancellationToken cancellationToken = default)
    {
        var cached = _cachedFacilities?.FirstOrDefault(f => f.FacId == facilityId);
        if (cached is not null)
        {
            return cached;
        }

        var facilities = await GetFacilitiesAsync(null, cancellationToken);
        return facilities.FirstOrDefault(f => f.FacId == facilityId);
    }

    public async Task<IReadOnlyList<string>> GetCategoryNamesForFacilityAsync(int facilityId, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _apiClient.GetAsync<List<string>>($"api/Facility/{facilityId}/category-field-names", cancellationToken);
            return result ?? new List<string>();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch category names for facility {FacilityId}", facilityId);
            return Array.Empty<string>();
        }
    }

    public async Task<FacilityAdminModel?> GetFacilityManagementAsync(int facilityId, CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAsync<FacilityAdminModel>($"api/Facility/{facilityId}", cancellationToken);
    }
}

