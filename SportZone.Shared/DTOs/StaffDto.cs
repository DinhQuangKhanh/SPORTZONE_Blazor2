using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace SportZone.Shared.DTOs
{
    public class StaffDto
    {
        public int UId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateOnly? Dob { get; set; }
        public string? Image { get; set; }
        public int? FacId { get; set; }
        public DateOnly? StartTime { get; set; }
        public DateOnly? EndTime { get; set; }
        public string Status { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public string? FacilityName { get; set; }
    }

    public class UpdateStaffDto
    {
        [EmailAddress(ErrorMessage = "�?nh d?ng email kh�ng h?p l?.")]
        public string? Email { get; set; }

        public string? Status { get; set; }

        [StringLength(100, ErrorMessage = "T�n kh�ng du?c vu?t qu� 100 k� t?.")]
        public string? Name { get; set; }

        [Phone(ErrorMessage = "�?nh d?ng s? di?n tho?i kh�ng h?p l?.")]
        [StringLength(20, MinimumLength = 10, ErrorMessage = "S? di?n tho?i ph?i t? 10 d?n 20 k� t?.")]
        public string? Phone { get; set; }
        public DateOnly? Dob { get; set; }

        public IFormFile? ImageFile { get; set; }
        public bool RemoveImage { get; set; } = false;

        [Range(1, int.MaxValue, ErrorMessage = "FacId ph?i l� m?t s? nguy�n duong.")]
        public int? FacId { get; set; }
        public DateOnly? StartTime { get; set; }
        public DateOnly? EndTime { get; set; }
    }
}
