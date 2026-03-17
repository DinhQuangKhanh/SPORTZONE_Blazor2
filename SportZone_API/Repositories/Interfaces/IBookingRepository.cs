using SportZone.Shared.DTOs;
using SportZone_API.Models;

namespace SportZone_API.Repository.Interfaces
{
    public interface IBookingRepository
    {
        /// <summary>
        /// T?o booking m?i
        /// </summary>
        Task<Booking> CreateBookingAsync(BookingCreateDTO bookingDto, string? statusPayment = null);
        /// <summary>
        /// L?y booking theo ID
        /// </summary>
        Task<BookingDetailDTO?> GetBookingByIdAsync(int bookingId);
        /// <summary>
        /// L?y t?t c? các slot dã du?c book cho m?t booking
        /// </summary>
        Task<IEnumerable<FieldBookingSchedule>> GetBookedSlotsByBookingIdAsync(int bookingId);
        /// <summary>
        /// Ki?m tra slot th?i gian có kh? d?ng không
        /// </summary>
        Task<bool> CheckTimeSlotAvailabilityAsync(int fieldId, DateOnly date, TimeOnly startTime, TimeOnly endTime);
        /// <summary>
        /// H?y booking
        /// </summary>
        Task<bool> CancelBookingAsync(int bookingId);

        /// <summary>
        /// Xóa hoàn toàn booking kh?i database
        /// </summary>
        Task<bool> DeleteBookingAsync(int bookingId);
        /// <summary>
        /// L?y booking don gi?n theo ID
        /// </summary>
        Task<Booking?> GetBookingEntityByIdAsync(int bookingId);
        /// <summary>
        /// L?y booking theo customer
        /// </summary>
        Task<IEnumerable<BookingResponseDTO>> GetBookingsByUserAsync(int userId);

        /// <summary>
        /// Validate slots có available không và thu?c cùng facility/date không
        /// </summary>
        Task<(bool IsValid, string ErrorMessage)> ValidateSelectedSlotsAsync(List<int> selectedSlotIds, int? fieldId = null, int? facilityId = null);

        /// <summary>
        /// L?y FieldBookingSchedule theo ID
        /// </summary>
        Task<FieldBookingSchedule?> GetFieldBookingScheduleByIdAsync(int scheduleId);

        /// <summary>
        /// L?y Service theo ID
        /// </summary>
        Task<Service?> GetServiceByIdAsync(int serviceId);

        /// <summary>
        /// L?y Discount theo ID
        /// </summary>
        Task<Discount?> GetDiscountByIdAsync(int discountId);

        /// <summary>
        /// C?p nh?t booking
        /// </summary>
        Task<bool> UpdateBookingAsync(Booking booking);

    }

}
