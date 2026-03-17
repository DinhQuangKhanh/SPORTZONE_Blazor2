using System;
using System.ComponentModel.DataAnnotations;

namespace SportZone.Shared.DTOs
{
    public class FieldPricingDto
    {
        public int PricingId { get; set; }
        public int FieldId { get; set; }
        public TimeOnly StartTime { get; set; } 
        public TimeOnly EndTime { get; set; }   
        public decimal Price { get; set; }
    }

    public class FieldPricingCreateDto
    {
        [Required(ErrorMessage = "Mã sân là b?t bu?c.")]
        public int FieldId { get; set; }

        [Required(ErrorMessage = "Th?i gian b?t d?u c?a khung giá là b?t bu?c.")]
        public TimeOnly StartTime { get; set; } 

        [Required(ErrorMessage = "Th?i gian k?t thúc c?a khung giá là b?t bu?c.")]
        public TimeOnly EndTime { get; set; } 

        [Required(ErrorMessage = "Giá cho khung gi? này là b?t bu?c.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "Giá ph?i l?n hon 0.")]
        public decimal Price { get; set; }
    }

    public class FieldPricingUpdateDto
    {
        public TimeOnly? StartTime { get; set; } 
        public TimeOnly? EndTime { get; set; }   

        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "Giá ph?i l?n hon 0.")]
        public decimal? Price { get; set; }
    }
}
