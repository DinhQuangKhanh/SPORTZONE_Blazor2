namespace SportZone_Blazor.Models;

public class BookingWizardState
{
    public int? FacilityId { get; set; }
    public DateOnly BookingDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string StartTime { get; set; } = "08:00";
    public string EndTime { get; set; } = "09:00";
    public int ParticipantCount { get; set; } = 10;
    public bool RequiresCoach { get; set; }
    public bool RequiresEquipment { get; set; }
    public string? Notes { get; set; }

    public bool IsValid
    {
        get
        {
            var (start, end) = GetTimes();
            return FacilityId.HasValue && start is not null && end is not null && end > start;
        }
    }

    public (TimeOnly? Start, TimeOnly? End) GetTimes() =>
        (ParseTime(StartTime), ParseTime(EndTime));

    private static TimeOnly? ParseTime(string? value) =>
        TimeOnly.TryParse(value, out var result) ? result : null;
}

