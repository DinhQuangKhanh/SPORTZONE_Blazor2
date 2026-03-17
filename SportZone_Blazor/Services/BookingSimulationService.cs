using System.Linq;
using SportZone_Blazor.Models;

namespace SportZone_Blazor.Services;

public interface IBookingSimulationService
{
    IReadOnlyList<string> GetRecommendedTimeSlots(DateOnly date);
    BookingWizardState CreateDefaultState();
}

public class BookingSimulationService : IBookingSimulationService
{
    public IReadOnlyList<string> GetRecommendedTimeSlots(DateOnly date)
    {
        var baseHour = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 7 : 8;
        return Enumerable.Range(0, 6)
            .Select(offset => $"{baseHour + offset:00}:00 - {baseHour + offset + 1:00}:00")
            .ToList();
    }

    public BookingWizardState CreateDefaultState() => new();
}

