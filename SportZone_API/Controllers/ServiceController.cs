using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SportZone_API.Attributes;
using SportZone.Shared.DTOs;
using SportZone_API.Services.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace SportZone_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ServiceController : ControllerBase
    {
        private readonly IServiceService _serviceService;
        private readonly IOrderServiceService _orderServiceService;
        public ServiceController(IServiceService serviceService, IOrderServiceService orderServiceService)
        {
            _serviceService = serviceService;
            _orderServiceService = orderServiceService;
        }

        [HttpGet("GetAllService")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllServices()
        {
            try
            {
                var services = await _serviceService.GetAllServicesAsync();
                return Ok(new
                {
                    success = true,
                    message = "L?y danh sách d?ch v? thành công",
                    data = services,
                    count = services.Count()
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = "Có l?i x?y ra khi l?y danh sách d?ch v?",
                    error = ex.Message
                });
            }
        }

        [HttpGet("GetServiceById/{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetServiceById(int id)
        {
            try
            {
                var service = await _serviceService.GetServiceByIdAsync(id);
                if (service == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "D?ch v? không t?n t?i"
                    });
                }
                return Ok(new
                {
                    success = true,
                    message = "L?y thông tin d?ch v? thành công",
                    data = service
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = "Có l?i x?y ra khi l?y thông tin d?ch v?",
                    error = ex.Message
                });
            }
        }

        [HttpGet("facility/{facilityId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetServicesByFacilityId(int facilityId)
        {
            try
            {
                var services = await _serviceService.GetServicesByFacilityIdAsync(facilityId);
                return Ok(new
                {
                    success = true,
                    message = "L?y danh sách d?ch v? theo Facility ID thành công",
                    data = services,
                    count = services.Count()
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = "Có l?i x?y ra khi l?y danh sách d?ch v? theo Facility ID",
                    error = ex.Message
                });
            }
        }

        [HttpGet("status/{status}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetServicesByStatus(string status)
        {
            try
            {
                var services = await _serviceService.GetServicesByStatusAsync(status);
                return Ok(new
                {
                    success = true,
                    message = $"L?y danh sách d?ch v? có tr?ng thái '{status}' thành công",
                    data = services,
                    count = services.Count()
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
                    message = "Có l?i x?y ra khi l?y danh sách d?ch v? theo tr?ng thái",
                    error = ex.Message
                });
            }
        }

        [HttpPost("Add/Service")]
        [RoleAuthorize("2,4")]
        public async Task<IActionResult> CreateService([FromForm] CreateServiceDTO createServiceDTO)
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

                var service = await _serviceService.CreateServiceAsync(createServiceDTO);
                return CreatedAtAction(nameof(GetServiceById), new { id = service.ServiceId }, new
                {
                    success = true,
                    message = "T?o d?ch v? thành công",
                    data = service
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = "Có l?i x?y ra khi t?o d?ch v?",
                    error = ex.Message
                });
            }
        }

        [HttpPut("UpdateService/{id}")]
        [RoleAuthorize("2,4")]
        public async Task<IActionResult> UpdateService(int id, [FromForm] UpdateServiceDTO updateServiceDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "D? li?u không h?p l?",
                        errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage))
                    });
                }

                var service = await _serviceService.UpdateServiceAsync(id, updateServiceDto);
                if (service == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm th?y d?ch v? d? c?p nh?t"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "C?p nh?t d?ch v? thành công",
                    data = service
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
                    message = "Có l?i x?y ra khi c?p nh?t d?ch v?",
                    error = ex.Message
                });
            }
        }

        [HttpDelete("DeleteService/{id}")]
        [RoleAuthorize("2,4")]
        public async Task<IActionResult> DeleteService(int id)
        {
            try
            {
                var result = await _serviceService.DeleteServiceAsync(id);
                if (!result)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm th?y d?ch v? d? xóa"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "Xóa d?ch v? thành công"
                });
            }
            catch (InvalidOperationException ex)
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
                    message = "Có l?i x?y ra khi xóa d?ch v?",
                    error = ex.Message
                });
            }
        }

        [HttpGet("pagination")]
        [AllowAnonymous]
        public async Task<IActionResult> GetServicesWithPagination([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            try
            {
                var (services, totalCount) = await _serviceService.GetServicesWithPaginationAsync(pageNumber, pageSize);

                var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

                return Ok(new
                {
                    success = true,
                    message = "L?y danh sách d?ch v? v?i phân trang thành công",
                    data = services,
                    pagination = new
                    {
                        currentPage = pageNumber,
                        pageSize,
                        totalCount,
                        totalPages,
                        hasNextPage = pageNumber < totalPages,
                        hasPreviousPage = pageNumber > 1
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
                    message = "Có l?i x?y ra khi l?y danh sách d?ch v? v?i phân trang",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Thêm service vào order
        /// </summary>
        [HttpPost("order/add")]
        public async Task<IActionResult> AddServiceToOrder([FromBody] OrderServiceCreateDTO orderServiceDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "D? li?u không h?p l?",
                        errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage))
                    });
                }

                var orderService = await _orderServiceService.AddServiceToOrderAsync(orderServiceDto);

                return Ok(new
                {
                    success = true,
                    message = "Thêm service vào order thành công",
                    data = orderService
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
                    message = "Có l?i x?y ra khi thêm service vào order",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Xóa service kh?i order
        /// </summary>
        [HttpDelete("order/{orderServiceId}/remove")]
        public async Task<IActionResult> RemoveServiceFromOrder(int orderServiceId)
        {
            try
            {
                var result = await _orderServiceService.RemoveServiceFromOrderAsync(orderServiceId);
                if (!result)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm th?y OrderService d? xóa"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "Xóa service kh?i order thành công"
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
                    message = "Có l?i x?y ra khi xóa service kh?i order",
                    error = ex.Message
                });
            }
        }


        [HttpGet("order/{orderId}/services")]
        //[AllowAnonymous]
        [RoleAuthorize("2,4")]
        public async Task<IActionResult> GetOrderServices(int orderId)
        {
            try
            {
                var orderServices = await _orderServiceService.GetOrderServicesByOrderIdAsync(orderId);
                return Ok(new
                {
                    success = true,
                    message = "L?y danh sách d?ch v? trong order thành công",
                    data = orderServices,
                    count = orderServices.Count()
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
                    message = "Có l?i x?y ra khi l?y danh sách d?ch v? trong order",
                    error = ex.Message
                });
            }
        }

        [HttpPut("order/{orderServiceId}/update/Service/Quantity")]
        //[AllowAnonymous]
        [RoleAuthorize("2,4")]
        public async Task<IActionResult> UpdateOrderServiceAsync(int orderServiceId, [FromBody] OrderServiceUpdateDTO updateDTO)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "D? li?u không h?p l?",
                        errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage))
                    });
                }

                var orderService = await _orderServiceService.UpdateOrderServiceAsync(orderServiceId, updateDTO);
                if (orderService == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm th?y OrderService d? c?p nh?t"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "C?p nh?t s? lu?ng d?ch v? trong order thành công",
                    data = orderService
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
                    message = "Có l?i x?y ra khi c?p nh?t OrderService",
                    error = ex.Message
                });
            }
        }
    }
}
