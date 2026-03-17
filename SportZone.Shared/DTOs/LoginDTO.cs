using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SportZone.Shared.DTOs
{
    public class LoginDTO
    {
        [Required(ErrorMessage = "Email là bắt buộc")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string UEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mật khẩu là bắt buộc")]
        public string UPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO cho logout request
    /// </summary>
    public class LogoutDTO
    {
        [Required(ErrorMessage = "User ID là bắt buộc")]
        public int UId { get; set; }

        /// <summary>
        /// JWT Token hi?n t?i (d? invalidate)
        /// </summary>
        public string? Token { get; set; }
    }

    /// <summary>
    /// DTO cho logout response
    /// </summary>
    public class LogoutResponseDTO
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public DateTime LogoutTime { get; set; }
        public int UserId { get; set; }
    }

    /// <summary>
    /// DTO cho th�ng tin facility c?a user sau khi login
    /// </summary>
    public class FacilityInfoLoginDTO
    {
        /// <summary>
        /// Facility ID cho Staff (Staff du?c assign v�o 1 facility c? th?)
        /// </summary>
        public int? FacId { get; set; }

        /// <summary>
        /// T�n facility (cho Staff)
        /// </summary>
        public string? FacilityName { get; set; }

        /// <summary>
        /// Danh s�ch facilities cho FieldOwner (FieldOwner c� th? s? h?u nhi?u facility)
        /// </summary>
        public List<FacilityBasicDTO>? Facilities { get; set; }
    }

    /// <summary>
    /// DTO co b?n cho facility information
    /// </summary>
    public class FacilityBasicDTO
    {
        public int FacId { get; set; }
        public string? Name { get; set; }
        public string? Address { get; set; }
        public string? Description { get; set; }
    }

    public class LoginResponseDTO
    {
        public int UId { get; set; }
        public int? RoleId { get; set; }
        public string? UEmail { get; set; }
        public string? UPassword { get; set; }
        public string? UStatus { get; set; }
        public DateTime? UCreateDate { get; set; }
        public bool? IsExternalLogin { get; set; }
        public bool? IsVerify { get; set; }

        // Th�ng tin t? b?ng Role
        public string? RoleName { get; set; }

        // Th�ng tin Name v� Phone t? c�c b?ng con
        public string? Name { get; set; }
        public string? Phone { get; set; }

        // C�c collection kh�c
        public List<object> Bookings { get; set; } = new List<object>();
        public List<object> Notifications { get; set; } = new List<object>();
        public List<object> Orders { get; set; } = new List<object>();
        public List<object> Payments { get; set; } = new List<object>();
    }
}
