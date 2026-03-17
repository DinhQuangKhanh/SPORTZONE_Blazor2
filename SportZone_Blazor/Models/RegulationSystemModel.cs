namespace SportZone_Blazor.Models;

public class RegulationSystemModel
{
    public int RegulationSystemId { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public string? Status { get; set; }
    public DateTime? CreateAt { get; set; }
    public DateTime? UpdateAt { get; set; }
}

