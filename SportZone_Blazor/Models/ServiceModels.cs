namespace SportZone_Blazor.Models;

public class ServiceModel
{
    public int ServiceId { get; set; }
    public int? FacId { get; set; }
    public string? ServiceName { get; set; }
    public decimal? Price { get; set; }
    public string? Status { get; set; }
    public string? Image { get; set; }
    public string? Description { get; set; }
    public string? FacilityAddress { get; set; }
}

public class ServiceEnvelope<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
    public int? Count { get; set; }
}

