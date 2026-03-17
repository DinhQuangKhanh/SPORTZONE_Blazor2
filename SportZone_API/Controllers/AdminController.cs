using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportZone_API.Attributes;
using SportZone.Shared.DTOs;
using SportZone_API.Services.Interfaces;
using Swashbuckle.AspNetCore.Annotations;
using System.Linq;

namespace SportZone_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _adminService;

        public AdminController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        [HttpGet("/get-all-account")]
        [RoleAuthorize("2,3")]
        [SwaggerOperation(Summary = "L?y to�n b? Account : Admin, Shop")]
        public async Task<IActionResult> GetAllAccount()
        {
            try
            {
                var users = await _adminService.GetAllAccount();
                return Ok(new
                {
                    success = true,
                    message = "L?y danh s�ch t�i kho?n th�nh c�ng",
                    data = users,
                    count = users.Count()
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = $"L?i server: {ex.Message}"
                });
            }
        }

        [HttpGet("/search-users")]
        [RoleAuthorize("3")]
        [SwaggerOperation(Summary = "Search t�i kho?n : Admin")]
        public async Task<IActionResult> SearchUsers([FromQuery] SearchUserDto searchDto)
        {
            try
            {
                if (searchDto == null)
                {
                    searchDto = new SearchUserDto();
                }

                var users = await _adminService.SearchUsers(searchDto);

                return Ok(new
                {
                    success = true,
                    message = "T�m ki?m t�i kho?n th�nh c�ng",
                    data = users,
                    count = users.Count()
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = $"L?i server: {ex.Message}"
                });
            }
        }

        [HttpPost("/create-account")]
        [RoleAuthorize("3")]
        [SwaggerOperation(Summary = "T?o t�i kho?n : Admin")]
        public async Task<IActionResult> CreateAccount([FromBody] CreateAccountDto createAccountDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new { Field = x.Key, Errors = x.Value.Errors.Select(e => e.ErrorMessage) });

                    return BadRequest(new
                    {
                        success = false,
                        message = "D? li?u kh�ng h?p l?",
                        errors = errors
                    });
                }

                var createdUser = await _adminService.CreateAccount(createAccountDto);

                return CreatedAtAction(nameof(CreateAccount), new
                {
                    success = true,
                    message = "T?o t�i kho?n th�nh c�ng",
                    data = new
                    {
                        userId = createdUser.UId,
                        email = createdUser.UEmail,
                        roleId = createdUser.RoleId,
                        status = createdUser.UStatus,
                        createDate = createdUser.UCreateDate,                        
                        roleInfo = (object?)(createdUser.RoleId switch
                        {
                            1 => createdUser.Customer,
                            2 => createdUser.FieldOwner,
                            3 => createdUser.Admin,
                            4 => createdUser.Staff,
                            _ => null
                        })
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = $"L?i server: {ex.Message}"
                });
            }
        }

        [HttpPut("/update-account/{userId}")]
        [RoleAuthorize("3")]
        [SwaggerOperation(Summary = "Cập nhật tài khoản : Admin")]
        public async Task<IActionResult> UpdateAccount(int userId, [FromBody] UpdateAccountDto updateAccountDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new { Field = x.Key, Errors = x.Value.Errors.Select(e => e.ErrorMessage) });

                    return BadRequest(new
                    {
                        success = false,
                        message = "Dữ liệu không hợp lệ",
                        errors = errors
                    });
                }

                var updatedUser = await _adminService.UpdateAccount(userId, updateAccountDto);

                return Ok(new
                {
                    success = true,
                    message = "Cập nhật tài khoản thành công",
                    data = updatedUser
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = $"Lỗi server: {ex.Message}"
                });
            }
        }

        [HttpPut("/update-account-status/{userId}")]
        [RoleAuthorize("3")]
        [SwaggerOperation(Summary = "Chặn/Gỡ chặn tài khoản : Admin")]
        public async Task<IActionResult> UpdateAccountStatus(int userId, [FromBody] UpdateAccountStatusDto statusDto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(statusDto.Status))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Status không được để trống"
                    });
                }

                var result = await _adminService.UpdateAccountStatus(userId, statusDto.Status);

                if (result)
                {
                    return Ok(new
                    {
                        success = true,
                        message = statusDto.Status == "Active" ? "Gỡ chặn tài khoản thành công" : "Chặn tài khoản thành công"
                    });
                }

                return BadRequest(new
                {
                    success = false,
                    message = "Không thể cập nhật trạng thái tài khoản"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = $"Lỗi server: {ex.Message}"
                });
            }
        }

        [HttpDelete("/delete-account/{userId}")]
        [RoleAuthorize("3")]
        [SwaggerOperation(Summary = "Xóa tài khoản : Admin")]
        public async Task<IActionResult> DeleteAccount(int userId)
        {
            try
            {
                var result = await _adminService.DeleteAccount(userId);

                if (result)
                {
                    return Ok(new
                    {
                        success = true,
                        message = "Xóa tài khoản thành công"
                    });
                }

                return NotFound(new
                {
                    success = false,
                    message = "Không tìm thấy tài khoản"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = $"Lỗi server: {ex.Message}"
                });
            }
        }
    }
}
