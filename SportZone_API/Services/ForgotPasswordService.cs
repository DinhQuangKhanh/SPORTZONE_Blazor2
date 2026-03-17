using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using SportZone.Shared.DTOs;
using SportZone_API.Models;
using SportZone_API.Repositories.Interfaces;
using SportZone_API.Services.Interfaces;
using System.Net;
using System.Net.Mail;

namespace SportZone_API.Services
{
    public class ForgotPasswordService : IForgotPasswordService
    {
        private readonly IForgotPasswordRepository _repository;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly SendEmail _emailSettings;
        private readonly IMemoryCache _cache;

        public ForgotPasswordService(
            IForgotPasswordRepository repository,
            IPasswordHasher<User> passwordHasher,
            IOptions<SendEmail> emailOptions,
            IMemoryCache cache)
        {
            _repository = repository;
            _passwordHasher = passwordHasher;
            _emailSettings = emailOptions.Value;
            _cache = cache;
        }

        public async Task<ServiceResponse<string>> SendCodeAsync(ForgotPasswordDto dto)
        {
            var user = await _repository.GetUserByEmailAsync(dto.Email);
            if (user == null)
                return Fail("Email không t?n t?i."); 

            var code = new Random().Next(100000, 999999).ToString();
            var cacheKey = $"ResetCode:{code}";
            _cache.Set(cacheKey, dto.Email, TimeSpan.FromMinutes(10));

            var mail = new MailMessage
            {
                From = new MailAddress(_emailSettings.Email, _emailSettings.DisplayName),
                Subject = "Mã xác nh?n quên m?t kh?u", 
                Body = $"Mã xác nh?n c?a b?n là: {code}" 
            };
            mail.To.Add(dto.Email);

            using (var smtp = new SmtpClient(_emailSettings.Host, _emailSettings.Port))
            {
                smtp.Credentials = new NetworkCredential(_emailSettings.Email, _emailSettings.Password);
                smtp.EnableSsl = true;
                await smtp.SendMailAsync(mail);
            }

            return new ServiceResponse<string> { Success = true, Message = "Mã xác nh?n dã du?c g?i d?n email." }; 
        }

        public async Task<ServiceResponse<string>> ResetPasswordAsync(VerifyCodeDto dto)
        {
            var cacheKey = $"ResetCode:{dto.Code}";

            if (!_cache.TryGetValue(cacheKey, out string email))
                return Fail("Mã xác nh?n không tìm th?y ho?c dã h?t h?n."); 

            if (!RegisterService.IsValidPassword(dto.NewPassword))
                return Fail("M?t kh?u ph?i có ít nh?t 10 ký t?, bao g?m ch? hoa, ch? thu?ng, s? và ký t? d?c bi?t."); 

            if (dto.NewPassword != dto.ConfirmPassword)
                return Fail("M?t kh?u xác nh?n không kh?p."); 

            var user = await _repository.GetUserByEmailAsync(email);
            if (user == null)
                return Fail("Không tìm th?y ngu?i dùng."); 

            user.UPassword = _passwordHasher.HashPassword(user, dto.NewPassword);
            await _repository.SaveUserAsync();
            _cache.Remove(cacheKey);

            return new ServiceResponse<string> { Success = true, Message = "M?t kh?u dã du?c thay d?i thành công." }; 
        }

        private static ServiceResponse<string> Fail(string msg) => new() { Success = false, Message = msg };
    }
}
