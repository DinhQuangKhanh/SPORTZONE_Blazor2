using SportZone_API.Models;
using SportZone.Shared.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;


namespace SportZone_API.Repositories.Interfaces
{
    public interface IFieldBookingScheduleRepository
    {
        Task<IEnumerable<FieldBookingSchedule>> GetAllSchedulesAsync();
        Task<FieldBookingSchedule?> GetScheduleByIdAsync(int id);
        Task AddRangeSchedulesAsync(IEnumerable<FieldBookingSchedule> schedules);
        //Task UpdateScheduleAsync(FieldBookingSchedule schedule);
        //Task<bool> DeleteScheduleAsync(int id);
        Task<IEnumerable<FieldBookingSchedule>> GetSchedulesByFieldAndDateRangeAsync(int fieldId, DateOnly startDate, DateOnly endDate);
        Task<FieldBookingScheduleByDateDto> GetSchedulesByFacilityAndDateAsync(int facilityId, DateOnly date);
        Task<IEnumerable<FieldBookingSchedule>> GetSchedulesByFieldIdAsync(int fieldId);
        Task UpdateRangeSchedulesAsync(IEnumerable<FieldBookingSchedule> schedules);

        // Thêm phuong th?c m?i d? xóa m?t lo?t các l?ch
        Task DeleteRangeSchedulesAsync(IEnumerable<FieldBookingSchedule> schedules);
    }
}
