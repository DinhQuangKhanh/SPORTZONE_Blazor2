using Microsoft.Extensions.Logging;
using SportZone_Blazor.Models;

namespace SportZone_Blazor.Services;

public interface IDashboardService
{
    Task<DashboardSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default);
}

public class DashboardService(
    IFacilityService facilityService,
    IServiceCatalog serviceCatalog,
    ILogger<DashboardService> logger) : IDashboardService
{
    private readonly IFacilityService _facilityService = facilityService;
    private readonly IServiceCatalog _serviceCatalog = serviceCatalog;
    private readonly ILogger<DashboardService> _logger = logger;

    public async Task<DashboardSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var facilitiesTask = _facilityService.GetFacilitiesAsync(null, cancellationToken);
            var servicesTask = _serviceCatalog.GetServicesAsync(cancellationToken);

            await Task.WhenAll(facilitiesTask, servicesTask);

            var facilities = facilitiesTask.Result;
            var services = servicesTask.Result;

            var highlightedFacilities = facilities.OrderByDescending(f => f.CategoryFields.Count).Take(3).ToList();
            var popularServices = services.Take(4).ToList();
            var totalCategories = facilities.SelectMany(f => f.CategoryFields).Select(c => c.CategoryFieldName).Distinct().Count();

            var metrics = new List<DashboardMetric>
            {
                new()
                {
                    Key = "facilities",
                    Label = "Cơ sở đang hoạt động",
                    PrimaryValue = facilities.Count.ToString(),
                    SecondaryText = "Đã đồng bộ từ SportZone_API",
                    Icon = "bi-building-check"
                },
                new()
                {
                    Key = "services",
                    Label = "Dịch vụ bổ trợ",
                    PrimaryValue = services.Count.ToString(),
                    SecondaryText = "Bao gồm đồ uống, huấn luyện viên...",
                    Icon = "bi-briefcase"
                },
                new()
                {
                    Key = "categories",
                    Label = "Loại sân",
                    PrimaryValue = totalCategories.ToString(),
                    SecondaryText = "Hệ thống tự động phân loại",
                    Icon = "bi-layers"
                }
            };

            return new DashboardSnapshot
            {
                Metrics = metrics,
                HighlightedFacilities = highlightedFacilities,
                PopularServices = popularServices,
                GeneratedAt = DateTimeOffset.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to assemble dashboard snapshot");
            throw;
        }
    }
}

