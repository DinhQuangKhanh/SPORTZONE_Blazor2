using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace SportZone.Shared.DTOs
{
    // DTO ch�nh cho Service
    public class ServiceDTO
    {
        public int ServiceId { get; set; }
        public int? FacId { get; set; }
        public string? ServiceName { get; set; }
        public decimal? Price { get; set; }
        public string? Status { get; set; }
        public string? Image { get; set; }
        public string? Description { get; set; }

        // Th�ng tin Facility li�n quan
        public string? FacilityAddress { get; set; }
    }

    // DTO cho t?o Service m?i
    public class CreateServiceDTO
    {
        [Required(ErrorMessage = "Facility ID l� b?t bu?c")]
        public int FacId { get; set; }

        [Required(ErrorMessage = "T�n d?ch v? l� b?t bu?c")]
        [StringLength(200, ErrorMessage = "T�n d?ch v? kh�ng du?c vu?t qu� 200 k� t?")]
        public string ServiceName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Gi� d?ch v? l� b?t bu?c")]
        [Range(0, double.MaxValue, ErrorMessage = "Gi� d?ch v? ph?i l?n hon 0")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Tr?ng th�i l� b?t bu?c")]
        [RegularExpression("^(Active|Inactive)$", ErrorMessage = "Tr?ng th�i ch? c� th? l� 'Active' ho?c 'Inactive'")]
        public string Status { get; set; } = "Active";

        public IFormFile? ImageFile { get; set; }

        [StringLength(1000, ErrorMessage = "M� t? kh�ng du?c vu?t qu� 1000 k� t?")]
        public string? Description { get; set; }
    }

    // DTO cho c?p nh?t Service
    public class UpdateServiceDTO
    {
        public int? FacId { get; set; }

        [StringLength(200, ErrorMessage = "T�n d?ch v? kh�ng du?c vu?t qu� 200 k� t?")]
        public string? ServiceName { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Gi� d?ch v? ph?i l?n hon 0")]
        public decimal? Price { get; set; }

        [RegularExpression("^(Active|Inactive)$", ErrorMessage = "Tr?ng th�i ch? c� th? l� 'Active' ho?c 'Inactive'")]
        public string? Status { get; set; }

        public IFormFile? ImageFile { get; set; }

        [StringLength(1000, ErrorMessage = "M� t? kh�ng du?c vu?t qu� 1000 k� t?")]
        public string? Description { get; set; }

        public bool RemoveImage { get; set; } = false;
    }

    // DTO ph?n h?i chi ti?t v?i th�ng tin quan h?
    public class ServiceResponseDTO
    {
        public int ServiceId { get; set; }
        public int? FacId { get; set; }
        public string? ServiceName { get; set; }
        public decimal? Price { get; set; }
        public string? Status { get; set; }
        public string? Image { get; set; }
        public string? Description { get; set; }

        // Th�ng tin Facility
        public FacilityInfoDTO? Facility { get; set; }

        // S? lu?ng don h�ng d� s? d?ng d?ch v? n�y
        public int OrderCount { get; set; }
    }

    // DTO th�ng tin co b?n c?a Facility
    public class FacilityInfomationDTO
    {
        public int FacId { get; set; }
        public string? Address { get; set; }
        public string? Description { get; set; }
    }
}
