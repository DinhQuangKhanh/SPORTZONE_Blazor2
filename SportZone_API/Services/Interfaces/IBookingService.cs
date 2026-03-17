using SportZone.Shared.DTOs;
using SportZone_API.Models;

namespace SportZone_API.Services.Interfaces
{
    public interface IBookingService
    {
        /// <summary>
        /// T?o booking m?i (customer ho?c guest)
        /// </summary>
        Task<BookingDetailDTO> CreateBookingAsync(BookingCreateDTO bookingDto);

        /// <summary>
        /// L?y chi ti?t booking theo ID
        /// </summary>
        Task<BookingDetailDTO?> GetBookingDetailAsync(int bookingId);

        /// <summary>
        /// H?y booking
        /// </summary>
        Task<bool> CancelBookingAsync(int bookingId);

        /// <summary>
        /// L?y danh sách booking theo customer
        /// </summary>
        Task<IEnumerable<BookingResponseDTO>> GetUserBookingsAsync(int userId);
        /// <summary>
        /// Validate booking business rules
        /// </summary>
        Task<(bool IsValid, string ErrorMessage)> ValidateBookingRulesAsync(BookingCreateDTO bookingDto);

        /// <summary>
        /// Ki?m tra slot th?i gian có tr?ng không v?i Date và Time riêng bi?t
        /// </summary>
        Task<bool> CheckTimeSlotAvailabilityAsync(int fieldId, DateOnly date, TimeOnly startTime, TimeOnly endTime);

        /// <summary>
        /// Tính toán t?ng ti?n cho booking
        /// </summary>
        Task<ServiceResponse<decimal>> CalculateTotalAmount(CalculateAmountDTO calculateDto);

        /// <summary>
        /// T?o booking t?m th?i v?i status Pending cho thanh toán
        /// </summary>
        Task<ServiceResponse<BookingDetailDTO>> CreatePendingBookingAsync(BookingCreateDTO bookingDto, string orderId);

        /// <summary>
        /// Xác nh?n booking sau khi thanh toán thành công
        /// </summary>
        Task<bool> ConfirmBookingAsync(int bookingId);

        /// <summary>
        /// Xóa booking pending và gi?i phóng slot
        /// </summary>
        Task<bool> CancelPendingBookingAsync(int bookingId);

        /// <summary>
        /// Xóa các booking pending h?t h?n (du?c g?i b?i background service)
        /// </summary>
        Task CleanupExpiredPendingBookingsAsync();

        /// <summary>
        /// L?y danh sách pending bookings (d? debug)
        /// </summary>
        Task<List<PendingBookingDto>> GetPendingBookingsAsync();

    }
}
