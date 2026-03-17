using System.ComponentModel.DataAnnotations;

namespace SportZone.Shared.DTOs
{
    public class FieldCreateDTO
    {
        [Required(ErrorMessage = "Tên sân là b?t bu?c")]
        [MaxLength(50, ErrorMessage = "Tên sân không du?c quá 50 ký t?")]
        public string FieldName { get; set; } = string.Empty;

        [Required(ErrorMessage = "ID co s? là b?t bu?c")]
        public int FacId { get; set; }

        [Required(ErrorMessage = "Lo?i sân là b?t bu?c")]
        public int CategoryId { get; set; }

        public string? Description { get; set; }

        public bool IsBookingEnable { get; set; } = true;
    }

    public class FieldUpdateDTO
    {
        [MaxLength(50, ErrorMessage = "Tên sân không du?c quá 50 ký t?")]
        public string? FieldName { get; set; }

        public int? CategoryId { get; set; }

        public string? Description { get; set; }

        public bool? IsBookingEnable { get; set; }
    }

    public class FieldResponseDTO
    {
        public int FieldId { get; set; }
        public int? FacId { get; set; }
        public string? FacilityAddress { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? FieldName { get; set; }
        public string? Description { get; set; }
        public bool? IsBookingEnable { get; set; }
    }

    public class FieldScheduleDTO
    {
        public int ScheduleId { get; set; }
        public int? FieldId { get; set; }
        public string? FieldName { get; set; }
        public int? BookingId { get; set; }
        public string? BookingTitle { get; set; }
        public TimeOnly? StartTime { get; set; }
        public TimeOnly? EndTime { get; set; }
        public DateOnly? Date { get; set; }
        public string? Notes { get; set; }
        public string? Status { get; set; }
        public decimal? Price { get; set; }
        public string? GuestName { get; set; }
        public string? GuestPhone { get; set; }
    }
}
