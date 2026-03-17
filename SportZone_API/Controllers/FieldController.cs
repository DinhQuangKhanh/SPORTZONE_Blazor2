using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SportZone_API.Attributes;
using SportZone.Shared.DTOs;
using SportZone_API.Services.Interfaces;

namespace SportZone_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class FieldController : ControllerBase
    {
        private readonly IFieldService _fieldService;
        public FieldController(IFieldService fieldService)
        {
            _fieldService = fieldService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllFields()
        {
            try
            {
                var fields = await _fieldService.GetAllFieldsAsync();
                return Ok(new
                {
                    success = true, 
                    message = "L?y danh sách sân thành công",
                    data = fields,
                    count = fields.Count()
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

        [HttpGet("GetAllFields/Search/")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllFields([FromQuery] string? search = null)
        {
            try
            {
                IEnumerable<FieldResponseDTO> fields;
                if (!string.IsNullOrWhiteSpace(search))
                {
                    fields = await _fieldService.GetAllFieldsAsync(search); 
                }
                else
                {
                    fields = await _fieldService.GetAllFieldsAsync();
                }
                return Ok(new
                {   
                    success = true,
                    message = string.IsNullOrWhiteSpace(search) ? "L?y danh sách sân thành công" : $"Tìm ki?m sân v?i t? khóa '{search}' thành công",
                    data = fields,
                    conut = fields.Count(),
                    searchTerm = search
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

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetFieldByID(int id)
        {
            try
            {
                var field = await _fieldService.GetFieldByIdAsync(id);
                if (field == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm th?y sân"
                    });
                }
                return Ok(new
                {
                    success = true,
                    message = "L?y thông tin sân thành công",
                    data = field
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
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

        [HttpGet("facility/{facId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetFieldByFacility(int facId)
        {
            try
            {
                var fields = await _fieldService.GetFieldsByFacilityAsync(facId);
                return Ok(new
                {
                    success = true,
                    message = "L?y danh sách sân theo co s? thành công",
                    data = fields,
                    count = fields.Count(),
                    facilityId = facId
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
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

        [HttpGet("category/{categoryId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetFieldsByCategory(int categoryId)
        {
            try
            {
                var fields = await _fieldService.GetFieldsByCategoryAsync(categoryId);
                return Ok(new
                {
                    success = true,
                    message = "L?y danh sách sân theo lo?i thành công",
                    data = fields,
                    count = fields.Count(),
                    categoryId = categoryId
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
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

        [HttpGet("user/{userId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetFieldsByUserId(int userId)
        {
            try
            {
                var fields = await _fieldService.GetFieldsByUserIdAsync(userId);
                return Ok(new
                {
                    success = true,
                    message = "L?y danh sách sân theo user thành công",
                    data = fields,
                    count = fields.Count(),
                    userId = userId
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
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

        [HttpGet("{fieldId}/schedule")]
        [AllowAnonymous]
        public async Task<IActionResult> GetFieldSchedule(int fieldId)
        {
            try
            {
                var schedules = await _fieldService.GetFieldScheduleByFieldIdAsync(fieldId);
                return Ok(new
                {
                    success = true,
                    message = "L?y l?ch sân thành công",
                    data = schedules,
                    count = schedules.Count(),
                    fieldId = fieldId
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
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

        [HttpPost("Create-Field")]
        [RoleAuthorize("2")]
        public async Task<IActionResult> CreateField([FromBody] FieldCreateDTO fieldDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "D? li?u không h?p l?",
                        errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)
                    });
                }
                var field = await _fieldService.CreateFieldAsync(fieldDto);
                return CreatedAtAction(nameof(GetFieldByID), new { id = field.FieldId }, new
                {
                    success = true,
                    message = "T?o sân m?i thành công",
                    data = new
                    {
                        field.FieldId,
                        field.FieldName,
                        field.FacId,
                        field.CategoryId,
                        field.Description,
                    }
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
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

        [HttpPut("{id}")]
        [RoleAuthorize("2")]
        public async Task<IActionResult> UpdateField(int id, [FromBody] FieldUpdateDTO fieldDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "D? li?u không h?p l?",
                        errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)
                    });
                }
                var result = await _fieldService.UpdateFieldAsync(id, fieldDto);
                if (!result)
                {
                    return NotFound(new
                    {
                        success = true,
                        message = "Không tìm th?y sân d? c?p nh?t"
                    });
                }
                return Ok(new
                {
                    success = true,
                    message = "C?p nh?t sân thành công",
                    fieldId = id
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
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

        [HttpDelete("{id}")]
        [RoleAuthorize("2")]
        public async Task<IActionResult> DeleteField(int id)
        {
            try
            {
                var result = await _fieldService.DeleteFieldAsync(id);
                if (!result)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm th?y sân d? xóa"
                    });
                }
                return Ok(new
                {
                    success = true,
                    message = "Xóa sân thành công",
                    fieldId = id
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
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
    }
}
