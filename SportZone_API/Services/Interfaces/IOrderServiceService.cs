using SportZone_API.Models;
using SportZone.Shared.DTOs;

namespace SportZone_API.Services.Interfaces
{
    public interface IOrderServiceService
    {
        /// <summary>
        /// Thêm service vào order
        /// </summary>
        Task<OrderServiceDTO> AddServiceToOrderAsync(OrderServiceCreateDTO orderServiceDto);

        /// <summary>
        /// L?y thông tin OrderService theo ID
        /// </summary>
        Task<OrderServiceDTO?> GetOrderServiceByIdAsync(int orderServiceId);

        /// <summary>
        /// L?y t?t c? services trong order
        /// </summary>
        Task<IEnumerable<OrderServiceDTO>> GetOrderServicesByOrderIdAsync(int orderId);

        /// <summary>
        /// C?p nh?t s? lu?ng service trong order
        /// </summary>
        Task<OrderServiceDTO?> UpdateOrderServiceAsync(int orderServiceId, OrderServiceUpdateDTO updateDto);

        /// <summary>
        /// Xóa service kh?i order
        /// </summary>
        Task<bool> RemoveServiceFromOrderAsync(int orderServiceId);
    }
}
