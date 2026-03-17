using SportZone.Shared.DTOs;
using SportZone_API.Models;

namespace SportZone_API.Repository.Interfaces
{
    public interface IOrderFieldIdRepository
    {
        /// <summary>
        /// T?o OrderFieldId
        /// </summary>
        Task<OrderFieldId> CreateOrderFieldIdAsync(OrderFieldIdCreateDTO orderFieldIdDto);

        /// <summary>
        /// L?y OrderFieldId theo OrderId
        /// </summary>
        Task<IEnumerable<OrderFieldIdDTO>> GetOrderFieldIdsByOrderIdAsync(int orderId);

        /// <summary>
        /// L?y OrderFieldId theo FieldId
        /// </summary>
        Task<IEnumerable<OrderFieldIdDTO>> GetOrderFieldIdsByFieldIdAsync(int fieldId);
    }
}
