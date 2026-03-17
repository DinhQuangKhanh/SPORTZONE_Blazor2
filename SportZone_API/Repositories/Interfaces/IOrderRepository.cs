using SportZone.Shared.DTOs;
using SportZone_API.Models;

namespace SportZone_API.Repositories.Interfaces
{
    public interface IOrderRepository
    {
        /// <summary>
        /// T?o Order t? Booking
        /// </summary>
        Task<Order> CreateOrderFromBookingAsync(OrderCreateDTO orderDto);
        /// <summary>
        /// L?y Order theo BookingId
        /// </summary>
        Task<OrderDTO?> GetOrderByBookingIdAsync(int bookingId);

        Task<OrderDTO?> UpdateOrderContentPaymentAsync(int orderId, int option);
        Task<OrderDTO?> GetOrderByIdAsync(int orderId);

        /// <summary>
        /// L?y t?ng doanh thu c?a ch? sân
        /// </summary>
        Task<OwnerRevenueDTO> GetOwnerTotalRevenueAsync(int ownerId, DateTime? startDate = null, DateTime? endDate = null, int? facilityId = null);

        /// <summary>
        /// L?y thông tin chi ti?t Order theo ScheduleId
        /// </summary>
        Task<OrderDetailByScheduleDTO?> GetOrderByScheduleIdAsync(int scheduleId);

        /// <summary>
        /// L?y thông tin don gi?n (tên, di?n tho?i, gi? d?t, ngày d?t) theo ScheduleId
        /// </summary>
        Task<OrderSlotDetailDTO?> GetOrderSlotDetailByScheduleIdAsync(int scheduleId);
    }
}
