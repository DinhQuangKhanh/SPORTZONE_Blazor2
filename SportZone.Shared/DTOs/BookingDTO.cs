using System.ComponentModel.DataAnnotations;

namespace SportZone.Shared.DTOs
{
    /// <summary>
    /// DTO d? t?o booking m?i
    /// </summary>
    public class BookingCreateDTO
    {
        public int? UserId { get; set; }

        [MaxLength(100, ErrorMessage = "Ti�u d? kh�ng du?c qu� 100 k� t?")]
        public string? Title { get; set; }

        [Required(ErrorMessage = "Ph?i ch?n �t nh?t 1 slot th?i gian")]
        [MinLength(1, ErrorMessage = "Ph?i ch?n �t nh?t 1 slot th?i gian")]
        public List<int> SelectedSlotIds { get; set; } = new List<int>();

        // Validation fields - d? validate v� filter slots
        public int? FieldId { get; set; } // N?u mu?n restrict slots ch? thu?c 1 field c? th?
        public int? FacilityId { get; set; } // Validate slots thu?c facility n�y

        // Guest booking fields
        [MaxLength(100, ErrorMessage = "T�n kh�ch kh�ng du?c qu� 100 k� t?")]
        public string? GuestName { get; set; }

        [MaxLength(20, ErrorMessage = "S? di?n tho?i kh�ng du?c qu� 20 k� t?")]
        public string? GuestPhone { get; set; }

        // Optional services and discount
        public List<int>? ServiceIds { get; set; }
        public int? DiscountId { get; set; }

        public string? Notes { get; set; }

        /// <summary>
        /// Phương thức thanh toán: "vnpay" hoặc "cash"
        /// </summary>
        public string PaymentMethod { get; set; } = "vnpay";
    }

    /// <summary>
    /// DTO t�nh to�n t?ng ti?n v?i multiple slots
    /// </summary>
    public class CalculateAmountDTO
    {
        [Required(ErrorMessage = "Ph?i ch?n �t nh?t 1 slot th?i gian")]
        [MinLength(1, ErrorMessage = "Ph?i ch?n �t nh?t 1 slot th?i gian")]
        public List<int> SelectedSlotIds { get; set; } = new List<int>();

        public List<int>? ServiceIds { get; set; }
        public int? DiscountId { get; set; }
    }

    /// <summary>
    /// DTO d? c?p nh?t booking
    /// </summary>
    public class BookingUpdateDTO
    {
        [MaxLength(100, ErrorMessage = "Ti�u d? kh�ng du?c qu� 100 k� t?")]
        public string? Title { get; set; }

        public DateOnly? Date { get; set; }

        public TimeOnly? StartTime { get; set; }

        public TimeOnly? EndTime { get; set; }

        public string? Notes { get; set; }
    }

    /// <summary>
    /// DTO response cho booking
    /// </summary>
    public class BookingResponseDTO
    {
        public int BookingId { get; set; }
        public int FieldId { get; set; }
        public string? FieldName { get; set; }
        public string? FacilityName { get; set; }
        public string? FacilityAddress { get; set; }
        public int? UserId { get; set; }
        public string? CustomerName { get; set; }
        public string? Title { get; set; }
        public DateOnly? Date { get; set; }
        public TimeOnly? StartTime { get; set; }
        public TimeOnly? EndTime { get; set; }
        public string? Status { get; set; }
        public string? StatusPayment { get; set; }
        public DateTime? CreateAt { get; set; }
        public string? GuestName { get; set; }
        public string? GuestPhone { get; set; }
        public decimal? FieldPrice { get; set; }
        public decimal? TotalAmount { get; set; }
        public string? Notes { get; set; }

        // Related services
        public List<BookingServiceDTO>? Services { get; set; }
    }

    /// <summary>
    /// DTO chi ti?t d?y d? c?a booking
    /// </summary>
    public class BookingDetailDTO : BookingResponseDTO
    {
        public FieldInfoDTO? Field { get; set; }
        public CustomerInfoDTO? Customer { get; set; }
        public OrderInfoDTO? Order { get; set; }

        public List<BookingSlotDetailDTO>? BookedSlots { get; set; }

    }

    /// <summary>
    /// DTO chi ti?t slot trong booking
    /// </summary>
    public class BookingSlotDetailDTO
    {
        public int ScheduleId { get; set; }
        public int FieldId { get; set; }
        public string? FieldName { get; set; }
        public DateOnly Date { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public decimal? Price { get; set; }
        public string Status { get; set; } = "Booked";
        public string? Notes { get; set; }
    }

    /// <summary>
    /// DTO th�ng tin s�n trong booking
    /// </summary>
    public class FieldInfoDTO
    {
        public int FieldId { get; set; }
        public string? FieldName { get; set; }
        public string? Description { get; set; }
        public decimal? Price { get; set; }
        public string? CategoryName { get; set; }
        public FacilityInfoDTO? Facility { get; set; }
    }

    /// <summary>
    /// DTO th�ng tin co s? trong booking
    /// </summary>
    public class FacilityInfoDTO
    {
        public int FacId { get; set; }
        public string? Address { get; set; }
        public TimeOnly? OpenTime { get; set; }
        public TimeOnly? CloseTime { get; set; }
        public string? Description { get; set; }
    }

    /// <summary>
    /// DTO th�ng tin kh�ch h�ng trong booking
    /// </summary>
    public class CustomerInfoDTO
    {
        public int UserId { get; set; }
        public string? Name { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
    }

    /// <summary>
    /// DTO th�ng tin don h�ng trong booking
    /// </summary>
    public class OrderInfoDTO
    {
        public int OrderId { get; set; }
        public decimal? TotalAmount { get; set; }
        public string? StatusPayment { get; set; }
        public string? ContentPayment { get; set; }
        public DateTime? CreateAt { get; set; }
        public List<BookingServiceDTO>? Services { get; set; }
        public DiscountInfoDTO? Discount { get; set; }
    }

    /// <summary>
    /// DTO d?ch v? trong booking
    /// </summary>
    public class BookingServiceDTO
    {
        public int ServiceId { get; set; }
        public string? ServiceName { get; set; }
        public decimal? Price { get; set; }
        public int? Quantity { get; set; }
        public decimal? TotalPrice { get; set; }
    }

    /// <summary>
    /// DTO th�ng tin gi?m gi�
    /// </summary>
    public class DiscountInfoDTO
    {
        public int DiscountId { get; set; }
        public decimal? DiscountPercentage { get; set; }
        public string? Description { get; set; }
    }

    /// <summary>
    /// DTO l?c l?ch s? booking
    /// </summary>
    public class BookingHistoryFilterDTO
    {
        public int? UserId { get; set; }
        public string? Status { get; set; }
        public DateOnly? DateFrom { get; set; }
        public DateOnly? DateTo { get; set; }
        public int Page { get; set; } = 1;
        public int Limit { get; set; } = 10;
    }

    /// <summary>
    /// DTO d? t�ch h?p booking v?i payment
    /// </summary>
    public class BookingWithPaymentDto
    {
        public BookingCreateDTO BookingData { get; set; }
        public VNPayRequestDto PaymentData { get; set; }
    }

}
