using System.ComponentModel.DataAnnotations;

namespace SportZone.Shared.DTOs
{
    /// <summary>
    /// DTO d? t?o discount m?i
    /// </summary>
    public class DiscountCreateDTO
    {
        [Required(ErrorMessage = "Facility ID là b?t bu?c")]
        public int FacId { get; set; }

        [Required(ErrorMessage = "Ph?n tram gi?m giá là b?t bu?c")]
        [Range(0, 100, ErrorMessage = "Ph?n tram gi?m giá ph?i t? 0 d?n 100")]
        public decimal DiscountPercentage { get; set; }

        [Required(ErrorMessage = "Ngày b?t d?u là b?t bu?c")]
        public DateOnly StartDate { get; set; }

        [Required(ErrorMessage = "Ngày k?t thúc là b?t bu?c")]
        public DateOnly EndDate { get; set; }

        [MaxLength(500, ErrorMessage = "Mô t? không du?c quá 500 ký t?")]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        [Range(1, int.MaxValue, ErrorMessage = "S? lu?ng ph?i l?n hon 0")]
        public int? Quantity { get; set; }
    }

    /// <summary>
    /// DTO d? c?p nh?t discount
    /// </summary>
    public class DiscountUpdateDTO
    {
        public decimal? DiscountPercentage { get; set; }
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public string? Description { get; set; }
        public bool? IsActive { get; set; }
        public int? Quantity { get; set; }
    }

    /// <summary>
    /// DTO response cho discount
    /// </summary>
    public class DiscountDTO
    {
        public int DiscountId { get; set; }
        public int FacId { get; set; }
        public string? FacilityName { get; set; }
        public decimal? DiscountPercentage { get; set; }
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public string? Description { get; set; }
        public bool? IsActive { get; set; }
        public int? Quantity { get; set; }
    }

    /// <summary>
    /// DTO d? validate discount
    /// </summary>
    public class DiscountValidationDTO
    {
        public int DiscountId { get; set; }
        public int FacId { get; set; }
        public decimal DiscountPercentage { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public bool IsActive { get; set; }
        public int? Quantity { get; set; }
        public string? Description { get; set; }
    }
    public class DiscountDto
    {
        public int FacId { get; set; }

        public decimal? DiscountPercentage { get; set; }

        public DateOnly? StartDate { get; set; }

        public DateOnly? EndDate { get; set; }

        public string? Description { get; set; }

        public bool? IsActive { get; set; }

        public int? Quantity { get; set; }
    }
}
