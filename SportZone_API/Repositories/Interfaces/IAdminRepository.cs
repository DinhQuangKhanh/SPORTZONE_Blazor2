using SportZone.Shared.DTOs;
using SportZone_API.Models;

namespace SportZone_API.Repositories.Interfaces
{
    public interface IAdminRepository
    {
        Task<List<User>> GetAllAccountAsync();
        Task<List<User>> SearchUsersAsync(SearchUserDto searchDto);
        Task<User> CreateAccountAsync(CreateAccountDto createAccountDto, string hashedPassword);
        Task<bool> IsEmailExistAsync(string email);
        Task<User?> GetUserByIdAsync(int userId);
        Task<User> UpdateAccountAsync(int userId, UpdateAccountDto updateAccountDto, string? hashedPassword = null);
        Task<bool> DeleteAccountAsync(int userId);
        Task<bool> UpdateUserStatusAsync(int userId, string status);
    }
}
