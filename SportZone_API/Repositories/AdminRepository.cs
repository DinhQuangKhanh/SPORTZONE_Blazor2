using Microsoft.EntityFrameworkCore;
using SportZone.Shared.DTOs;
using SportZone_API.Models;
using SportZone_API.Repositories.Interfaces;

namespace SportZone_API.Repositories
{
    public class AdminRepository : IAdminRepository
    {
        private readonly SportZoneContext _context;

        public AdminRepository(SportZoneContext context)
        {
            _context = context;
        }

        public async Task<List<User>> GetAllAccountAsync()
        {
            try
            {
                var user = await _context.Users.Include(u => u.Customer)
                    .Include(u => u.FieldOwner).Include(u => u.Staff).ToListAsync();
                return user;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y danh s�ch t�i kho?n: {ex.Message}", ex);
            }
        }

        public async Task<List<User>> SearchUsersAsync(SearchUserDto searchDto)
        {
            try
            {
                var query = _context.Users
                    .Include(u => u.Customer)
                    .Include(u => u.FieldOwner)
                    .Include(u => u.Staff)
                    .Include(u => u.Role)
                    .AsQueryable();

                if (!string.IsNullOrEmpty(searchDto.Email))
                {
                    query = query.Where(u => u.UEmail.Contains(searchDto.Email));
                }

                if (!string.IsNullOrEmpty(searchDto.Name))
                {
                    query = query.Where(u => 
                        (u.Customer != null && u.Customer.Name.Contains(searchDto.Name)) ||
                        (u.FieldOwner != null && u.FieldOwner.Name.Contains(searchDto.Name)) ||
                        (u.Staff != null && u.Staff.Name.Contains(searchDto.Name)));
                }

                if (!string.IsNullOrEmpty(searchDto.Phone))
                {
                    query = query.Where(u => 
                        (u.Customer != null && u.Customer.Phone.Contains(searchDto.Phone)) ||
                        (u.FieldOwner != null && u.FieldOwner.Phone.Contains(searchDto.Phone)) ||
                        (u.Staff != null && u.Staff.Phone.Contains(searchDto.Phone)));
                }

                if (!string.IsNullOrEmpty(searchDto.Status))
                {
                    query = query.Where(u => u.UStatus == searchDto.Status);
                }

                if (searchDto.RoleId.HasValue)
                {
                    query = query.Where(u => u.RoleId == searchDto.RoleId.Value);
                }

                var users = await query.OrderBy(u => u.UId).ToListAsync();

                return users;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi t�m ki?m t�i kho?n: {ex.Message}", ex);
            }
        }

        public async Task<bool> IsEmailExistAsync(string email)
        {
            try
            {
                return await _context.Users.AnyAsync(u => u.UEmail == email);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi ki?m tra email: {ex.Message}", ex);
            }
        }

        public async Task<User> CreateAccountAsync(CreateAccountDto createAccountDto, string hashedPassword)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var user = new User
                {
                    UEmail = createAccountDto.Email,
                    UPassword = hashedPassword,
                    RoleId = createAccountDto.RoleId,
                    UStatus = createAccountDto.Status ?? "Active",
                    UCreateDate = DateTime.Now,
                    IsExternalLogin = false,
                    IsVerify = true
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                switch (createAccountDto.RoleId)
                {
                    case 1: 
                        var admin = new Admin
                        {
                            UId = user.UId,
                            Name = createAccountDto.Name,
                            Phone = createAccountDto.Phone
                        };
                        _context.Admins.Add(admin);
                        break;

                    case 2: 
                        var customer = new Customer
                        {
                            UId = user.UId,
                            Name = createAccountDto.Name,
                            Phone = createAccountDto.Phone
                        };
                        _context.Customers.Add(customer);
                        break;

                    case 3: 
                        var fieldOwner = new FieldOwner
                        {
                            UId = user.UId,
                            Name = createAccountDto.Name,
                            Phone = createAccountDto.Phone
                        };
                        _context.FieldOwners.Add(fieldOwner);
                        break;

                    case 4: 
                        var staff = new Staff
                        {
                            UId = user.UId,
                            FacId = createAccountDto.FacilityId,
                            Name = createAccountDto.Name,
                            Phone = createAccountDto.Phone,
                            Image = createAccountDto.Image,
                            StartTime = createAccountDto.StartTime.HasValue ? DateOnly.FromDateTime(createAccountDto.StartTime.Value) : null,
                            EndTime = createAccountDto.EndTime.HasValue ? DateOnly.FromDateTime(createAccountDto.EndTime.Value) : null
                        };
                        _context.Staff.Add(staff);
                        break;

                    default:
                        throw new Exception("RoleId kh�ng h?p l?");
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                var createdUser = await _context.Users
                    .Include(u => u.Customer)
                    .Include(u => u.FieldOwner)
                    .Include(u => u.Staff)
                    .Include(u => u.Admin)
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.UId == user.UId);

                return createdUser!;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception($"L?i khi t?o t�i kho?n: {ex.Message}", ex);
            }
        }

        public async Task<User?> GetUserByIdAsync(int userId)
        {
            try
            {
                return await _context.Users
                    .Include(u => u.Customer)
                    .Include(u => u.FieldOwner)
                    .Include(u => u.Staff)
                    .Include(u => u.Admin)
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.UId == userId);
            }
            catch (Exception ex)
            {
                throw new Exception($"Lỗi khi lấy thông tin tài khoản: {ex.Message}", ex);
            }
        }

        public async Task<User> UpdateAccountAsync(int userId, UpdateAccountDto updateAccountDto, string? hashedPassword = null)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var user = await _context.Users
                    .Include(u => u.Customer)
                    .Include(u => u.FieldOwner)
                    .Include(u => u.Staff)
                    .Include(u => u.Admin)
                    .FirstOrDefaultAsync(u => u.UId == userId);

                if (user == null)
                {
                    throw new Exception("Không tìm thấy tài khoản");
                }

                if (!string.IsNullOrWhiteSpace(updateAccountDto.Email))
                {
                    var emailExists = await _context.Users.AnyAsync(u => u.UEmail == updateAccountDto.Email && u.UId != userId);
                    if (emailExists)
                    {
                        throw new Exception("Email đã tồn tại trong hệ thống");
                    }
                    user.UEmail = updateAccountDto.Email;
                }

                if (!string.IsNullOrWhiteSpace(updateAccountDto.Status))
                {
                    user.UStatus = updateAccountDto.Status;
                }

                if (!string.IsNullOrWhiteSpace(hashedPassword))
                {
                    user.UPassword = hashedPassword;
                }

                if (!string.IsNullOrWhiteSpace(updateAccountDto.Name) || !string.IsNullOrWhiteSpace(updateAccountDto.Phone))
                {
                    switch (user.RoleId)
                    {
                        case 1:
                            if (user.Admin != null)
                            {
                                if (!string.IsNullOrWhiteSpace(updateAccountDto.Name))
                                    user.Admin.Name = updateAccountDto.Name;
                                if (!string.IsNullOrWhiteSpace(updateAccountDto.Phone))
                                    user.Admin.Phone = updateAccountDto.Phone;
                            }
                            break;
                        case 2:
                            if (user.Customer != null)
                            {
                                if (!string.IsNullOrWhiteSpace(updateAccountDto.Name))
                                    user.Customer.Name = updateAccountDto.Name;
                                if (!string.IsNullOrWhiteSpace(updateAccountDto.Phone))
                                    user.Customer.Phone = updateAccountDto.Phone;
                            }
                            break;
                        case 3:
                            if (user.FieldOwner != null)
                            {
                                if (!string.IsNullOrWhiteSpace(updateAccountDto.Name))
                                    user.FieldOwner.Name = updateAccountDto.Name;
                                if (!string.IsNullOrWhiteSpace(updateAccountDto.Phone))
                                    user.FieldOwner.Phone = updateAccountDto.Phone;
                            }
                            break;
                        case 4:
                            if (user.Staff != null)
                            {
                                if (!string.IsNullOrWhiteSpace(updateAccountDto.Name))
                                    user.Staff.Name = updateAccountDto.Name;
                                if (!string.IsNullOrWhiteSpace(updateAccountDto.Phone))
                                    user.Staff.Phone = updateAccountDto.Phone;
                            }
                            break;
                    }
                }

                _context.Users.Update(user);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetUserByIdAsync(userId) ?? user;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception($"Lỗi khi cập nhật tài khoản: {ex.Message}", ex);
            }
        }

        public async Task<bool> DeleteAccountAsync(int userId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var user = await _context.Users
                    .Include(u => u.Customer)
                    .Include(u => u.FieldOwner)
                    .Include(u => u.Staff)
                    .Include(u => u.Admin)
                    .FirstOrDefaultAsync(u => u.UId == userId);

                if (user == null)
                {
                    return false;
                }

                if (user.Customer != null)
                {
                    _context.Customers.Remove(user.Customer);
                }
                if (user.FieldOwner != null)
                {
                    _context.FieldOwners.Remove(user.FieldOwner);
                }
                if (user.Staff != null)
                {
                    _context.Staff.Remove(user.Staff);
                }
                if (user.Admin != null)
                {
                    _context.Admins.Remove(user.Admin);
                }

                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception($"Lỗi khi xóa tài khoản: {ex.Message}", ex);
            }
        }

        public async Task<bool> UpdateUserStatusAsync(int userId, string status)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return false;
                }

                user.UStatus = status;
                _context.Users.Update(user);
                await _context.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"Lỗi khi cập nhật trạng thái tài khoản: {ex.Message}", ex);
            }
        }
    }
}
