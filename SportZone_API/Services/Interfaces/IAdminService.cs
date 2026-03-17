using SportZone.Shared.DTOs;
using SportZone_API.Models;

namespace SportZone_API.Services.Interfaces
{
    public interface IAdminService
    {
        Task<List<User>> GetAllAccount();
        Task<List<User>> SearchUsers(SearchUserDto searchDto);
        Task<User> CreateAccount(CreateAccountDto createAccountDto);
        Task<User> UpdateAccount(int userId, UpdateAccountDto updateAccountDto);
        Task<bool> DeleteAccount(int userId);
        Task<bool> UpdateAccountStatus(int userId, string status);
    }
}
