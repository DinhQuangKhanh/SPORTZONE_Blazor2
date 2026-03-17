using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SportZone.Shared.DTOs
{
    public class FieldBookingScheduleDto
    {
        public int ScheduleId { get; set; }
        public int FieldId { get; set; }
        public int? BookingId { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public string? Notes { get; set; }
        public DateOnly Date { get; set; }
        public string? Status { get; set; }
        public decimal? Price { get; set; } 
    }

    public class FieldBookingScheduleGenerateDto
    {
        [Required(ErrorMessage = "Mã sân là b?t bu?c.")]
        public int FieldId { get; set; }

        [Required(ErrorMessage = "Ngày b?t d?u là b?t bu?c.")]
        public DateOnly StartDate { get; set; }

        [Required(ErrorMessage = "Ngày k?t thúc là b?t bu?c.")]
        public DateOnly EndDate { get; set; }

        [Required(ErrorMessage = "Th?i gian b?t d?u hàng ngày là b?t bu?c (ví d?: 08:00:00).")]
        public TimeOnly DailyStartTime { get; set; }

        [Required(ErrorMessage = "Th?i gian k?t thúc hàng ngày là b?t bu?c (ví d?: 22:00:00).")]
        public TimeOnly DailyEndTime { get; set; }

        public string? Notes { get; set; }
    }

    //public class FieldBookingScheduleUpdateDto
    //{
    //    public TimeOnly? StartTime { get; set; }
    //    public TimeOnly? EndTime { get; set; }
    //    public string? Notes { get; set; }
    //    public string? Status { get; set; }
    //    public decimal? Price { get; set; }
    //}
    public class FieldBookingScheduleUpdateGenerateDto
    {
        [Required(ErrorMessage = "Mã sân là b?t bu?c.")]
        public int FieldId { get; set; }

        [Required(ErrorMessage = "Ngày b?t d?u là b?t bu?c.")]
        public DateOnly StartDate { get; set; }

        [Required(ErrorMessage = "Ngày k?t thúc là b?t bu?c.")]
        public DateOnly EndDate { get; set; }

        [Required(ErrorMessage = "Th?i gian b?t d?u hàng ngày là b?t bu?c.")]
        public TimeOnly DailyStartTime { get; set; }

        [Required(ErrorMessage = "Th?i gian k?t thúc hàng ngày là b?t bu?c.")]
        public TimeOnly DailyEndTime { get; set; }

        public string? Notes { get; set; }
    }

    public class FieldBookingScheduleDeleteGenerateDto
    {
        [Required(ErrorMessage = "Mã sân là b?t bu?c.")]
        public int FieldId { get; set; }

        [Required(ErrorMessage = "Ngày b?t d?u là b?t bu?c.")]
        public DateOnly StartDate { get; set; }

        [Required(ErrorMessage = "Ngày k?t thúc là b?t bu?c.")]
        public DateOnly EndDate { get; set; }
    }

    public class ScheduleGenerationResponseDto
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
