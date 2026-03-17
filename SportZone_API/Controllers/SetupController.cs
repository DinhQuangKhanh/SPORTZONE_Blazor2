using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SportZone_API.Models;
using SportZone.Shared.DTOs;

namespace SportZone_API.Controllers;

/// <summary>
/// Controller để setup hệ thống (chỉ dùng trong development)
/// </summary>
[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class SetupController : ControllerBase
{
    private readonly SportZoneContext _context;
    private readonly PasswordHasher<User> _passwordHasher;
    private readonly ILogger<SetupController> _logger;

    public SetupController(
        SportZoneContext context, 
        ILogger<SetupController> logger)
    {
        _context = context;
        _passwordHasher = new PasswordHasher<User>();
        _logger = logger;
    }

    /// <summary>
    /// Tạo tài khoản Admin đầu tiên
    /// Chỉ dùng trong development hoặc setup lần đầu
    /// </summary>
    [HttpPost("create-admin")]
    public async Task<IActionResult> CreateAdmin([FromBody] CreateAdminRequest request)
    {
        try
        {
            // Kiểm tra email đã tồn tại chưa
            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.UEmail == request.Email);

            if (existingUser != null)
            {
                return BadRequest(new { success = false, message = $"Email {request.Email} đã tồn tại trong hệ thống!" });
            }

            // Kiểm tra RoleId = 3 có tồn tại trong database không
            var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleId == 3);
            if (adminRole == null)
            {
                return BadRequest(new { success = false, message = "Role Admin (RoleId = 3) chưa tồn tại trong database. Vui lòng tạo Role trước." });
            }

            // Tạo User mới
            var user = new User
            {
                UEmail = request.Email,
                RoleId = 3, // RoleId = 3 là Admin
                UStatus = "Active",
                UCreateDate = DateTime.Now,
                IsExternalLogin = false,
                IsVerify = true
            };

            // Hash password
            user.UPassword = _passwordHasher.HashPassword(user, request.Password);

            // Thêm User vào database
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Tạo Admin record
            var admin = new Admin
            {
                UId = user.UId,
                Name = request.Name,
                Phone = request.Phone
            };

            _context.Admins.Add(admin);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"✅ Tạo tài khoản Admin thành công! Email: {request.Email}, UserId: {user.UId}");

            return Ok(new
            {
                success = true,
                message = "Tạo tài khoản Admin thành công!",
                data = new
                {
                    userId = user.UId,
                    email = user.UEmail,
                    name = admin.Name,
                    phone = admin.Phone,
                    roleId = user.RoleId
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo tài khoản Admin");
            return StatusCode(500, new { success = false, message = $"Lỗi: {ex.Message}" });
        }
    }
}

public class CreateAdminRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
}

