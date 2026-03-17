using Microsoft.Extensions.Logging;
using SportZone_Blazor.Models;

namespace SportZone_Blazor.Services;

public interface IServiceCatalog
{
    Task<IReadOnlyList<ServiceModel>> GetServicesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ServiceModel>> GetServicesByFacilityAsync(int facilityId, CancellationToken cancellationToken = default);
}

public class ServiceCatalog(IApiClient apiClient, ILogger<ServiceCatalog> logger) : IServiceCatalog
{
    private readonly IApiClient _apiClient = apiClient;
    private readonly ILogger<ServiceCatalog> _logger = logger;
    private IReadOnlyList<ServiceModel>? _cachedServices;
    private DateTimeOffset _cacheTime;

    public async Task<IReadOnlyList<ServiceModel>> GetServicesAsync(CancellationToken cancellationToken = default)
    {
        if (_cachedServices is not null && DateTimeOffset.UtcNow - _cacheTime < TimeSpan.FromMinutes(5))
        {
            return _cachedServices;
        }

        try
        {
            var envelope = await _apiClient.GetAsync<ServiceEnvelope<List<ServiceModel>>>("api/Service/GetAllService", cancellationToken);
            _cachedServices = envelope?.Data ?? new List<ServiceModel>();
            _cacheTime = DateTimeOffset.UtcNow;
            return _cachedServices;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to fetch service catalog");
            throw;
        }
    }

    public async Task<IReadOnlyList<ServiceModel>> GetServicesByFacilityAsync(int facilityId, CancellationToken cancellationToken = default)
    {
        try
        {
            var envelope = await _apiClient.GetAsync<ServiceEnvelope<List<ServiceModel>>>($"api/Service/facility/{facilityId}", cancellationToken);
            return envelope?.Data ?? new List<ServiceModel>();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to fetch services for facility {FacilityId}", facilityId);
            return Array.Empty<ServiceModel>();
        }
    }
}

