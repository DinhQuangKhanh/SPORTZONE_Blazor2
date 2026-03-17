using SportZone.Shared.DTOs;

namespace SportZone_API.Repository.Interfaces
{
    public interface IOrderFieldIdService
    {
        /// <summary>
        /// T?o OrderFieldId t? Order và FieldId
        /// </summary>
        Task<OrderFieldIdDTO> CreateOrderFieldIdAsync(int orderId, int fieldId);

        /// <summary>
        /// L?y OrderFieldIds theo OrderId
        /// </summary>
        Task<IEnumerable<OrderFieldIdDTO>> GetOrderFieldIdsByOrderIdAsync(int orderId);

        /// <summary>
        /// L?y OrderFieldIds theo FieldId
        /// </summary>
        Task<IEnumerable<OrderFieldIdDTO>> GetOrderFieldIdsByFieldIdAsync(int fieldId);
    }
}
