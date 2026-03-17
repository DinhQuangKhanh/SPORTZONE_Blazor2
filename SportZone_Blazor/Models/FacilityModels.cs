namespace SportZone_Blazor.Models;

public class FacilityDetailModel
{
    public int FacId { get; set; }
    public int UserId { get; set; }
    public string? Name { get; set; }
    public string? OpenTime { get; set; }
    public string? CloseTime { get; set; }
    public string? Address { get; set; }
    public string? Description { get; set; }
    public string? Subdescription { get; set; }
    public List<string> ImageUrls { get; set; } = new();
    public List<CategoryFieldModel> CategoryFields { get; set; } = new();

    public string DisplayOpenTime => FormatTime(OpenTime);
    public string DisplayCloseTime => FormatTime(CloseTime);

    private static string FormatTime(string? timeValue)
    {
        if (TimeOnly.TryParse(timeValue, out var parsed))
        {
            return parsed.ToString("HH:mm");
        }

        return timeValue ?? "N/A";
    }
}

public class CategoryFieldModel
{
    public int CategoryFieldId { get; set; }
    public string? CategoryFieldName { get; set; }
}

public class FacilityFilterModel
{
    public string? SearchText { get; set; }
    public string? CategoryFieldName { get; set; }
    public string? Address { get; set; }
}

public class FacilityAdminModel
{
    public int FacId { get; set; }
    public int UserId { get; set; }
    public string? Name { get; set; }
    public string? Address { get; set; }
    public string? Description { get; set; }
    public string? Subdescription { get; set; }
    public string? OpenTime { get; set; }
    public string? CloseTime { get; set; }
}

