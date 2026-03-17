using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportZone.Shared.DTOs;
using SportZone_API.Models;
using SportZone_API.Services.Interfaces;
using SportZone_API.Attributes;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Swashbuckle.AspNetCore.Annotations;

namespace SportZone_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FacilityController : ControllerBase
    {
        private readonly IFacilityService _facilityService;

        public FacilityController(IFacilityService facilityService)
        {
            _facilityService = facilityService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll([FromQuery] string? searchText)
        {
            try
            {
                var result = await _facilityService.GetAllFacilities(searchText);

                if (result.Success)
                {
                    return Ok(result.Data ?? Enumerable.Empty<FacilityDto>());
                }
                return BadRequest(new { error = result.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Ðã x?y ra l?i không mong mu?n khi l?y danh sách co s?. Vui lòng th? l?i sau." });
            }
        }

        [HttpGet("with-details")]
        [AllowAnonymous]
        [SwaggerOperation(Summary = "L?y các co s? lên Homepage bao g?m c? search text : Customer")]
        public async Task<IActionResult> GetAllWithDetails([FromQuery] string? searchText)
        {
            try
            {
                var result = await _facilityService.GetAllFacilitiesWithDetails(searchText);

                if (result.Success)
                {
                    return Ok(result.Data ?? Enumerable.Empty<FacilityDetailDto>());
                }
                return BadRequest(new { error = result.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Ðã x?y ra l?i không mong mu?n khi l?y danh sách co s? chi ti?t. Vui lòng th? l?i sau." });
            }
        }

        [HttpGet("filter")]
        [AllowAnonymous]
        [SwaggerOperation(Summary = "L?c co s? theo Category Field và d?a ch? : Customer")]
        public async Task<IActionResult> GetFacilitiesByFilter(
            [FromQuery] string? categoryFieldName = null, 
            [FromQuery] string? address = null)
        {
            try
            {
                var result = await _facilityService.GetFacilitiesByFilter(categoryFieldName, address);

                if (result.Success)
                {
                    return Ok(result.Data ?? Enumerable.Empty<FacilityDetailDto>());
                }
                return BadRequest(new { error = result.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Ðã x?y ra l?i không mong mu?n khi l?c danh sách co s?. Vui lòng th? l?i sau." });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                var result = await _facilityService.GetFacilityById(id);
                if (result == null)
                    return NotFound(new { message = $"Không tìm th?y co s? v?i ID {id}." }); 

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Ðã x?y ra l?i không mong mu?n khi l?y thông tin co s?. Vui lòng th? l?i sau." }); 
            }
        }

        [HttpPost]
        [RoleAuthorize("2")]
        public async Task<IActionResult> Create([FromForm] FacilityDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var create = await _facilityService.CreateFacility(dto);
                if (create.Success)
                    return StatusCode(201, new { create.Message, create.Data });

                return BadRequest(new { create.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Ðã x?y ra l?i không mong mu?n khi t?o co s?. Vui lòng th? l?i sau." }); 
            }
        }

        [HttpPut("{id}")]
        [RoleAuthorize("2")]
        public async Task<IActionResult> Update(int id, [FromForm] FacilityUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var update = await _facilityService.UpdateFacility(id, dto);
                if (update.Success)
                    return Ok(new { update.Message, update.Data });
                else
                {
                    return BadRequest(new { update.Message });
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Ðã x?y ra l?i không mong mu?n khi c?p nh?t co s?. Vui lòng th? l?i sau." });
            }
        }


        [HttpDelete("{id}")]
        [RoleAuthorize("2")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var delete = await _facilityService.DeleteFacility(id);
                if (delete.Success)
                    return Ok(new { delete.Message });
                else
                {
                    return BadRequest(new { delete.Message });
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Ðã x?y ra l?i không mong mu?n khi xóa co s?. Vui lòng th? l?i sau." }); 
            }
        }

        [HttpGet("by-user/{userId}")]
        [Authorize]
        public async Task<IActionResult> GetFacilitiesByUserId(int userId)
        {
            try
            {
                var result = await _facilityService.GetFacilitiesByUserId(userId);

                if (result.Success)
                {
                    return Ok(result.Data ?? Enumerable.Empty<FacilityDto>());
                }
                return BadRequest(new { error = result.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Ðã x?y ra l?i không mong mu?n khi l?y danh sách co s? theo ID ngu?i dùng. Vui lòng th? l?i sau." }); 
            }
        }

        [HttpGet("{facilityId}/category-field-names")]
        [AllowAnonymous]
        public async Task<IActionResult> GetCategoryFieldNamesForFacility(int facilityId)
        {
            try
            {
                var result = await _facilityService.GetCategoryFieldNamesByFacilityId(facilityId);

                if (result.Success)
                {
                    return Ok(result.Data ?? Enumerable.Empty<string>());
                }
                else
                {
                    if (result.Message.Contains("Không tìm th?y lo?i sân nào cho co s?"))
                    {
                        return NotFound(new { error = result.Message });
                    }
                    return BadRequest(new { error = result.Message });
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Ðã x?y ra l?i không mong mu?n khi l?y tên lo?i sân theo co s?. Vui lòng th? l?i sau." });
            }
        }
    }
}
