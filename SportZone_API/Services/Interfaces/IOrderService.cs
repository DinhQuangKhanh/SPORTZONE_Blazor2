using SportZone.Shared.DTOs;
using SportZone_API.Models;

namespace SportZone_API.Services.Interfaces
{
    public interface IOrderService
    {
        /// <summary>
        /// T?o Order t? Booking data
        /// </summary>
        Task<OrderDTO> CreateOrderFromBookingAsync(Booking booking, int? discountId = null);

        /// <summary>
        /// L?y Order theo ID
        /// </summary>
        Task<OrderDTO?> GetOrderByIdAsync(int orderId);

        /// <summary>
        /// L?y Order theo BookingId
        /// </summary>
        Task<OrderDTO?> GetOrderByBookingIdAsync(int bookingId);

        Task<OrderDTO?> UpdateOrderContentPaymentAsync(int orderId, int option);
        /// <summary>
        /// L?y t?ng doanh thu c?a ch? sân
        /// </summary>
        Task<OwnerRevenueDTO> GetOwnerTotalRevenueAsync(int ownerId, DateTime? startDate = null, DateTime? endDate = null, int? facilityId = null);

        /// <summary>
        /// L?y thông tin chi ti?t Order theo ScheduleId
        /// </summary>
        Task<OrderDetailByScheduleDTO?> GetOrderByScheduleIdAsync(int scheduleId);

        /// <summary>
        /// L?y thông tin don gi?n (khách + gi?/ ngày) theo ScheduleId
        /// </summary>
        Task<OrderSlotDetailDTO?> GetOrderSlotDetailByScheduleIdAsync(int scheduleId);
    }
}
