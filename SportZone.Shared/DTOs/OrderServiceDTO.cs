using System.ComponentModel.DataAnnotations;

namespace SportZone.Shared.DTOs
{
    /// <summary>
    /// DTO d? t?o OrderService m?i
    /// </summary>
    public class OrderServiceCreateDTO
    {
        [Required(ErrorMessage = "Order ID là b?t bu?c")]
        public int OrderId { get; set; }

        [Required(ErrorMessage = "Service ID là b?t bu?c")]
        public int ServiceId { get; set; }

        [Required(ErrorMessage = "S? lu?ng là b?t bu?c")]
        [Range(1, int.MaxValue, ErrorMessage = "S? lu?ng ph?i l?n hon 0")]
        public int Quantity { get; set; }
    }

    /// <summary>
    /// DTO d? c?p nh?t OrderService
    /// </summary>
    public class OrderServiceUpdateDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "S? lu?ng ph?i l?n hon 0")]
        public int? Quantity { get; set; }
    }

    /// <summary>
    /// DTO response cho OrderService
    public class OrderServiceDTO
    {
        public int OrderServiceId { get; set; }
        public int OrderId { get; set; }
        public int ServiceId { get; set; }
        public string? ServiceName { get; set; }
        public string? ServiceImage { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal TotalPrice { get; set; }
    }

    /// <summary>
    /// DTO d? tính toán t?ng ti?n service
    /// </summary>
    public class OrderServiceTotalDTO
    {
        public int OrderId { get; set; }
        public decimal TotalServicePrice { get; set; }
        public List<OrderServiceDTO> Services { get; set; } = new List<OrderServiceDTO>();
    }
}
