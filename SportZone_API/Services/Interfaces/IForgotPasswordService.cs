using SportZone.Shared.DTOs;

namespace SportZone_API.Services.Interfaces
{
    public interface IForgotPasswordService
    {
        Task<ServiceResponse<string>> SendCodeAsync(ForgotPasswordDto dto);
        Task<ServiceResponse<string>> ResetPasswordAsync(VerifyCodeDto dto);
    }
}
