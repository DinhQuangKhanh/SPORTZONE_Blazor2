using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace SportZone.Shared.DTOs
{
    public class RegisterDto
    {
        [Required(ErrorMessage = "T�n vai tr� kh�ng du?c d? tr?ng.")]
        [StringLength(50, ErrorMessage = "T�n vai tr� kh�ng du?c vu?t qu� 50 k� t?.")]
        public string RoleName { get; set; } = string.Empty;

        [Required(ErrorMessage = "T�n kh�ng du?c d? tr?ng.")]
        [StringLength(100, ErrorMessage = "T�n kh�ng du?c vu?t qu� 100 k� t?.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "S? di?n tho?i kh�ng du?c d? tr?ng.")]
        [StringLength(20, MinimumLength = 10, ErrorMessage = "S? di?n tho?i ph?i t? 10 d?n 20 k� t?.")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email kh�ng du?c d? tr?ng.")]
        [StringLength(100, ErrorMessage = "Email kh�ng du?c vu?t qu� 100 k� t?.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "M?t kh?u kh�ng du?c d? tr?ng.")]
        [StringLength(255, MinimumLength = 10, ErrorMessage = "M?t kh?u ph?i d�i �t nh?t 10 k� t?.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "X�c nh?n m?t kh?u kh�ng du?c d? tr?ng.")]
        [Compare("Password", ErrorMessage = "M?t kh?u v� x�c nh?n m?t kh?u kh�ng kh?p.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        // C�c tru?ng t�y ch?n cho Staff
        public DateOnly? Dob { get; set; }

        public IFormFile? ImageFile { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "FacId ph?i l� m?t s? nguy�n duong.")]
        public int? FacId { get; set; }
        public DateOnly? StartTime { get; set; }
        public DateOnly? EndTime { get; set; }
    }
}
