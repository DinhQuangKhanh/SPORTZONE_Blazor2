namespace SportZone_Blazor.Models;

public class DashboardSnapshot
{
    public List<DashboardMetric> Metrics { get; init; } = new();
    public IReadOnlyList<FacilityDetailModel> HighlightedFacilities { get; init; } = Array.Empty<FacilityDetailModel>();
    public IReadOnlyList<ServiceModel> PopularServices { get; init; } = Array.Empty<ServiceModel>();
    public DateTimeOffset GeneratedAt { get; init; } = DateTimeOffset.UtcNow;
}

public class DashboardMetric
{
    public string Key { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string PrimaryValue { get; init; } = string.Empty;
    public string SecondaryText { get; init; } = string.Empty;
    public string Icon { get; init; } = "bi-graph-up";
}

