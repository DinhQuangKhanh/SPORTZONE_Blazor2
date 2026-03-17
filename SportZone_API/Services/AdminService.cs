using Microsoft.AspNetCore.Identity;
using SportZone.Shared.DTOs;
using SportZone_API.Models;
using SportZone_API.Repositories.Interfaces;
using SportZone_API.Services.Interfaces;

namespace SportZone_API.Services
{
    public class AdminService : IAdminService
    {
        public IAdminRepository _adminRepository;
        private readonly IPasswordHasher<User> _passwordHasher;

        public AdminService(IAdminRepository adminRepository, IPasswordHasher<User> passwordHasher)
        {
            _adminRepository = adminRepository;
            _passwordHasher = passwordHasher;
        }

        public async Task<List<User>> GetAllAccount()
        {
            try
            {
                return await _adminRepository.GetAllAccountAsync();
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi l?y danh s�ch t�i kho?n: {ex.Message}", ex);
            }
        }

        public async Task<List<User>> SearchUsers(SearchUserDto searchDto)
        {
            try
            {
                if (searchDto == null)
                {
                    throw new ArgumentNullException(nameof(searchDto), "Search parameters kh�ng du?c null");
                }

                return await _adminRepository.SearchUsersAsync(searchDto);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi t�m ki?m t�i kho?n: {ex.Message}", ex);
            }
        }

        public async Task<User> CreateAccount(CreateAccountDto createAccountDto)
        {
            try
            {
                if (createAccountDto == null)
                {
                    throw new ArgumentNullException(nameof(createAccountDto), "D? li?u t?o t�i kho?n kh�ng du?c null");
                }

                
                var emailExists = await _adminRepository.IsEmailExistAsync(createAccountDto.Email);
                if (emailExists)
                {
                    throw new Exception("Email d� t?n t?i trong h? th?ng");
                }

                
                if (createAccountDto.RoleId < 1 || createAccountDto.RoleId > 4)
                {
                    throw new Exception("RoleId kh�ng h?p l?. RoleId ph?i t? 1-4");
                }

                
                if (createAccountDto.RoleId == 4 && !createAccountDto.FacilityId.HasValue)
                {
                    throw new Exception("Staff ph?i c� FacilityId");
                }

                
                var tempUser = new User(); 
                var hashedPassword = _passwordHasher.HashPassword(tempUser, createAccountDto.Password);

               
                var createdUser = await _adminRepository.CreateAccountAsync(createAccountDto, hashedPassword);

                return createdUser;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi t?o t�i kho?n: {ex.Message}", ex);
            }
        }

        public async Task<User> UpdateAccount(int userId, UpdateAccountDto updateAccountDto)
        {
            try
            {
                if (updateAccountDto == null)
                {
                    throw new ArgumentNullException(nameof(updateAccountDto), "Dữ liệu cập nhật tài khoản không được null");
                }

                var user = await _adminRepository.GetUserByIdAsync(userId);
                if (user == null)
                {
                    throw new Exception("Không tìm thấy tài khoản");
                }

                string? hashedPassword = null;
                if (!string.IsNullOrWhiteSpace(updateAccountDto.Password))
                {
                    var tempUser = new User();
                    hashedPassword = _passwordHasher.HashPassword(tempUser, updateAccountDto.Password);
                }

                return await _adminRepository.UpdateAccountAsync(userId, updateAccountDto, hashedPassword);
            }
            catch (Exception ex)
            {
                throw new Exception($"Lỗi service khi cập nhật tài khoản: {ex.Message}", ex);
            }
        }

        public async Task<bool> DeleteAccount(int userId)
        {
            try
            {
                if (userId <= 0)
                {
                    throw new ArgumentException("User ID không hợp lệ");
                }

                return await _adminRepository.DeleteAccountAsync(userId);
            }
            catch (Exception ex)
            {
                throw new Exception($"Lỗi service khi xóa tài khoản: {ex.Message}", ex);
            }
        }

        public async Task<bool> UpdateAccountStatus(int userId, string status)
        {
            try
            {
                if (userId <= 0)
                {
                    throw new ArgumentException("User ID không hợp lệ");
                }

                if (string.IsNullOrWhiteSpace(status))
                {
                    throw new ArgumentException("Status không được để trống");
                }

                return await _adminRepository.UpdateUserStatusAsync(userId, status);
            }
            catch (Exception ex)
            {
                throw new Exception($"Lỗi service khi cập nhật trạng thái tài khoản: {ex.Message}", ex);
            }
        }
    }
}
