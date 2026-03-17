using SportZone_API.Models;
using SportZone.Shared.DTOs;

namespace SportZone_API.Repositories.Interfaces
{
    public interface IOrderServiceRepository
    {
        /// <summary>
        /// T?o OrderService m?i
        /// </summary>
        Task<OrderServiceDTO> CreateOrderServiceAsync(OrderServiceCreateDTO orderServiceDto);
        /// <summary>
        /// L?y OrderService theo ID
        /// </summary>
        Task<OrderServiceDTO?> GetOrderServiceByIdAsync(int orderServiceId);
        /// <summary>
        /// L?y t?t c? OrderService theo Order ID
        /// </summary>
        Task<IEnumerable<OrderServiceDTO>> GetOrderServicesByOrderIdAsync(int orderId);
        /// <summary>
        /// C?p nh?t OrderService
        /// </summary>
        Task<OrderServiceDTO?> UpdateOrderServiceAsync(int orderServiceId, OrderServiceUpdateDTO updateDto);
        /// <summary>
        /// Xóa OrderService
        /// </summary>
        Task<bool> DeleteOrderServiceAsync(int orderServiceId);
        /// <summary>
        /// Tính t?ng ti?n service c?a Order
        /// </summary>
        Task<decimal> CalculateTotalServicePriceAsync(int orderId);

        /// <summary>
        /// C?p nh?t t?ng ti?n service vào Order
        /// </summary>
        Task<bool> UpdateOrderTotalServicePriceAsync(int orderId, decimal totalServicePrice);
    }
}
