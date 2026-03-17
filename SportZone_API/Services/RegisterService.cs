using AutoMapper;
using Microsoft.AspNetCore.Identity;
using SportZone.Shared.DTOs;
using SportZone_API.Models;
using SportZone_API.Repositories.Interfaces;
using SportZone_API.Services.Interfaces;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using SportZone_API.Helpers;
using System.IO;
using Microsoft.AspNetCore.SignalR;
using SportZone_API.Hubs;

namespace SportZone_API.Services
{
    public class RegisterService : IRegisterService
    {
        private readonly IRegisterRepository _repository;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly IMapper _mapper;
        private readonly IFacilityRepository _facilityRepository;
        private readonly SportZoneContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IHubContext<NotificationHub> _hubContext;

        public RegisterService(
            IRegisterRepository repository,
            IPasswordHasher<User> passwordHasher,
            IMapper mapper,
            IFacilityRepository facilityRepository,
            SportZoneContext context,
            IWebHostEnvironment env,
            IHubContext<NotificationHub> hubContext)
        {
            _repository = repository;
            _passwordHasher = passwordHasher;
            _mapper = mapper;
            _facilityRepository = facilityRepository;
            _context = context;
            _env = env;
            _hubContext = hubContext;
        }

        public async Task<ServiceResponse<string>> RegisterUserAsync(RegisterDto dto)
        {
            // Các thông báo l?i s? du?c tr? v? tr?c ti?p, không g?i qua SignalR
            if (!IsValidPhoneNumber(dto.Phone))
            {
                return Fail("Ð?nh d?ng s? di?n tho?i không h?p l?.");
            }

            if (!IsValidEmail(dto.Email))
            {
                return Fail("Ð?nh d?ng email không h?p l?.");
            }

            if (!IsValidPassword(dto.Password))
            {
                return Fail("M?t kh?u ph?i dài ít nh?t 10 ký t? và bao g?m ch? hoa, ch? thu?ng, s? và ký t? d?c bi?t.");
            }

            var existing = await _repository.GetUserByEmailAsync(dto.Email);
            if (existing != null)
            {
                return Fail($"Email '{dto.Email}' dã t?n t?i.");
            }

            var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == dto.RoleName);
            if (role == null)
            {
                return Fail($"Tên vai trò '{dto.RoleName}' không h?p l?. Vui lòng ch?n 'Customer', 'Field Owner' ho?c 'Staff'.");
            }

            if (dto.RoleName == "Customer")
            {
                if (dto.FacId.HasValue || dto.Dob.HasValue || dto.ImageFile != null || dto.StartTime.HasValue || dto.EndTime.HasValue)
                {
                    return Fail("Vai trò 'Customer' không du?c phép nh?p các thông tin c?a nhân viên.");
                }

                var user = _mapper.Map<User>(dto);
                user.RoleId = role.RoleId;
                user.UPassword = _passwordHasher.HashPassword(user, dto.Password);

                var customer = _mapper.Map<Customer>(dto);
                await _repository.RegisterUserWithCustomerAsync(user, customer);
                await _hubContext.Clients.Group("Admin").SendAsync("ReceiveNotification", $"Ngu?i dùng m?i '{dto.Email}' dã dang ký v?i vai trò Customer.");
                return new ServiceResponse<string> { Success = true, Message = "Ðang ký tài kho?n khách hàng thành công." };
            }
            else if (dto.RoleName == "Field_Owner")
            {
                if (dto.FacId.HasValue || dto.Dob.HasValue || dto.ImageFile != null || dto.StartTime.HasValue || dto.EndTime.HasValue)
                {
                    return Fail("Vai trò 'Field Owner' không du?c phép nh?p các thông tin c?a nhân viên.");
                }

                var user = _mapper.Map<User>(dto);
                user.RoleId = role.RoleId;
                user.UStatus = "Active";
                user.UPassword = _passwordHasher.HashPassword(user, dto.Password);

                var fieldOwner = _mapper.Map<FieldOwner>(dto);
                await _repository.RegisterUserWithFieldOwnerAsync(user, fieldOwner);
                await _hubContext.Clients.Group("Admin").SendAsync("ReceiveNotification", $"Ch? sân m?i '{dto.Email}' dã dang ký. Vui lòng xác minh.");
                return new ServiceResponse<string> { Success = true, Message = "Ðang ký tài kho?n ch? sân thành công." };
            }
            else if (dto.RoleName == "Admin")
            {
                var user = _mapper.Map<User>(dto);
                user.RoleId = role.RoleId;
                user.UPassword = _passwordHasher.HashPassword(user, dto.Password);
                user.UStatus = "Active";

                var admin = _mapper.Map<Admin>(dto);
                await _repository.RegisterUserWithAdminAsync(user, admin);

                return new ServiceResponse<string> { Success = true, Message = "Ðang ký tài kho?n Admin thành công." };
            }

            else if (dto.RoleName == "Staff")
            {
                if (!dto.FacId.HasValue || dto.FacId.Value <= 0)
                {
                    return Fail("Vui lòng cung c?p FacId h?p l? cho nhân viên.");
                }
                if (!dto.Dob.HasValue)
                {
                    return Fail("Ngày sinh không du?c d? tr?ng cho nhân viên.");
                }
                if (dto.StartTime.HasValue)
                {
                    var currentDate = DateOnly.FromDateTime(DateTime.Now);
                    var startDate = dto.StartTime.Value;
                    if (startDate < currentDate)
                    {
                        return Fail("Th?i gian b?t d?u làm vi?c không th? ? trong quá kh?.");
                    }
                }

                if (dto.StartTime.HasValue && dto.EndTime.HasValue && dto.StartTime.Value >= dto.EndTime.Value)
                {
                    return Fail("Th?i gian k?t thúc ph?i l?n hon th?i gian b?t d?u làm vi?c.");
                }

                var facility = await _facilityRepository.GetByIdAsync(dto.FacId.Value);
                if (facility == null)
                {
                    return Fail($"Không tìm th?y co s? v?i FacId '{dto.FacId.Value}'. Vui lòng cung c?p FacId h?p l?.");
                }

                string? imageUrl = null;
                if (dto.ImageFile != null)
                {
                    const string subFolderName = "StaffImages";
                    var (isValid, errorMessage) = ImageUpload.ValidateImage(dto.ImageFile);
                    if (!isValid)
                    {
                        return Fail(errorMessage);
                    }
                    imageUrl = await ImageUpload.SaveImageAsync(dto.ImageFile, _env.WebRootPath, subFolderName);
                    if (imageUrl == null)
                    {
                        return Fail("L?i khi luu file ?nh.");
                    }
                }

                try
                {
                    var user = _mapper.Map<User>(dto);
                    user.RoleId = role.RoleId;
                    user.UPassword = _passwordHasher.HashPassword(user, dto.Password);
                    user.UStatus = "Active";

                    var staff = _mapper.Map<Staff>(dto);
                    staff.Image = imageUrl;
                    await _repository.RegisterUserWithStaffAsync(user, staff);
                    await _hubContext.Clients.Group("Admin").SendAsync("ReceiveNotification", $"Nhân viên m?i '{dto.Email}' dã du?c dang ký cho co s? '{facility.Name}'.");
                    return new ServiceResponse<string> { Success = true, Message = "Ðang ký tài kho?n nhân viên thành công." };
                }
                catch (Exception ex)
                {
                    if (!string.IsNullOrEmpty(imageUrl))
                    {
                        ImageUpload.DeleteImage(imageUrl, _env.WebRootPath);
                    }

                    return Fail($"Ðã x?y ra l?i khi dang ký: {ex.Message}");
                }
            }
            else
            {
                return Fail("Tên vai trò không h?p l?.");
            }
        }

        private static ServiceResponse<string> Fail(string msg) => new() { Success = false, Message = msg };

        private static bool IsValidPhoneNumber(string phoneNumber)
        {
            var phonePattern = @"^[\+]?[0-9]?[\(\)\-\s\.]*[0-9]{8,15}$";
            return Regex.IsMatch(phoneNumber, phonePattern);
        }

        private static bool IsValidEmail(string email)
        {
            var emailPattern = @"^[\w-\.]+@([\w-]+\.)+[\w-]{2,4}$";
            return Regex.IsMatch(email, emailPattern);
        }

        public static bool IsValidPassword(string password)
        {
            if (password.Length < 10) return false;
            if (!Regex.IsMatch(password, @"[A-Z]")) return false;
            if (!Regex.IsMatch(password, @"[a-z]")) return false;
            if (!Regex.IsMatch(password, @"[0-9]")) return false;
            if (!Regex.IsMatch(password, @"[!@#$%^&*()_+\-=\[\]{}:;""'<>,.?/]")) return false;
            return true;
        }
    }
}
