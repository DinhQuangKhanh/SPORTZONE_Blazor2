using System.ComponentModel.DataAnnotations;

namespace SportZone.Shared.DTOs
{
    public class UpdateAccountDto
    {
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string? Email { get; set; }

        public string? Status { get; set; }

        [StringLength(100, ErrorMessage = "Tên không được vượt quá 100 ký tự.")]
        public string? Name { get; set; }

        [Phone(ErrorMessage = "Định dạng số điện thoại không hợp lệ.")]
        [StringLength(20, MinimumLength = 10, ErrorMessage = "Số điện thoại phải từ 10 đến 20 ký tự.")]
        public string? Phone { get; set; }

        // For password change (optional)
        [MinLength(6, ErrorMessage = "Password phải có ít nhất 6 ký tự")]
        public string? Password { get; set; }
    }
}

