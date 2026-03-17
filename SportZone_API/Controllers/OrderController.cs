using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SportZone_API.Attributes;
using SportZone.Shared.DTOs;
using SportZone_API.Services.Interfaces;
using System.Threading.Tasks; 

namespace SportZone_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OrderController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrderController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpGet("{orderId}")]
        [RoleAuthorize("2,4")]
        public async Task<IActionResult> GetOrderDetails(int orderId)
        {
            try
            {
                var response = await _orderService.GetOrderByIdAsync(orderId);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error retrieving order: {ex.Message}");
            }
        }

        [HttpPut("Order/{orderId}/Update/ContentPayment")]
        [RoleAuthorize("2,4")]

        public async Task<IActionResult> UpdateOrderContentPayment(int orderId, int option)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid data",
                        errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)
                    });
                }
                var response = await _orderService.UpdateOrderContentPaymentAsync(orderId,option);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error updating order content payment: {ex.Message}");
            }
        }

        [HttpGet("Owner/{ownerId}/TotalRevenue")]
        [RoleAuthorize("2,4")]
        public async Task<IActionResult> GetOwnerTotalRevenue(
            int ownerId,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] int? facilityId = null)
        {
            try
            {
                var revenueData = await _orderService.GetOwnerTotalRevenueAsync(ownerId, startDate, endDate, facilityId);
                return Ok(new
                {
                    success = true,
                    message = "L?y t?ng doanh thu thành công",
                    data = revenueData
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
                    message = "Có l?i x?y ra khi l?y t?ng doanh thu",
                    error = ex.Message
                });
            }
        }

        [HttpGet("owner/{ownerId}/monthlyRevenue")]
        [RoleAuthorize("2,4")]
        public async Task<IActionResult> GetOwnerMonthlyRevenue(
            int ownerId,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] int? facilityId = null)
        {
            try
            {
                var revenueData = await _orderService.GetOwnerTotalRevenueAsync(ownerId, startDate, endDate, facilityId);

                return Ok(new
                {
                    success = true,
                    message = "L?y th?ng kê doanh thu theo tháng thành công",
                    data = new
                    {
                        ownerId = revenueData.OwnerId,
                        ownerName = revenueData.OwnerName,
                        monthlyRevenue = revenueData.MonthlyRevenue,
                        totalRevenue = revenueData.TotalRevenue,
                        period = new
                        {
                            startDate = revenueData.StartDate,
                            endDate = revenueData.EndDate
                        }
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
                    message = "Có l?i x?y ra khi l?y th?ng kê doanh thu theo tháng",
                    error = ex.Message
                });
            }
        }

        [HttpGet("owner/{ownerId}/yearlyRevenue")]
        [RoleAuthorize("2,4")]
        public async Task<IActionResult> GetOwnerYearlyRevenue(
            int ownerId,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] int? facilityId = null)
        {
            try
            {
                var revenueData = await _orderService.GetOwnerTotalRevenueAsync(ownerId, startDate, endDate, facilityId);

                return Ok(new
                {
                    success = true,
                    message = "L?y th?ng kê doanh thu theo nam thành công",
                    data = new
                    {
                        ownerId = revenueData.OwnerId,
                        ownerName = revenueData.OwnerName,
                        yearlyRevenue = revenueData.YearlyRevenue,
                        totalRevenue = revenueData.TotalRevenue,
                        period = new
                        {
                            startDate = revenueData.StartDate,
                            endDate = revenueData.EndDate
                        }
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
                    message = "Có l?i x?y ra khi l?y th?ng kê doanh thu theo nam",
                    error = ex.Message
                });
            }
        }

        [HttpGet("owner/{ownerId}/facility-revenue")]
        [RoleAuthorize("2,4")]
        public async Task<IActionResult> GetOwnerFacilityRevenue(
            int ownerId,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            try
            {
                var revenueData = await _orderService.GetOwnerTotalRevenueAsync(ownerId, startDate, endDate, null);

                return Ok(new
                {
                    success = true,
                    message = "L?y th?ng kê doanh thu theo co s? thành công",
                    data = new
                    {
                        ownerId = revenueData.OwnerId,
                        ownerName = revenueData.OwnerName,
                        facilities = revenueData.Facilities,
                        totalRevenue = revenueData.TotalRevenue,
                        period = new
                        {
                            startDate = revenueData.StartDate,
                            endDate = revenueData.EndDate
                        }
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
                    message = "Có l?i x?y ra khi l?y th?ng kê doanh thu theo co s?",
                    error = ex.Message
                });
            }
        }

        [HttpGet("schedule/{scheduleId}")]
        [RoleAuthorize("2,4")]
        public async Task<IActionResult> GetOrderByScheduleId(int scheduleId)
        {
            try
            {
                var orderDetail = await _orderService.GetOrderByScheduleIdAsync(scheduleId);

                if (orderDetail == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = $"Không tìm th?y Order cho ScheduleId: {scheduleId}"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "L?y thông tin chi ti?t Order thành công",
                    data = orderDetail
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
                    message = "Có l?i x?y ra khi l?y thông tin chi ti?t Order",
                    error = ex.Message
                });
            }
        }

        [HttpGet("schedule/{scheduleId}/slot-detail")]
        [RoleAuthorize("2,4")]
        public async Task<IActionResult> GetOrderSlotDetailByScheduleId(int scheduleId)
        {
            try
            {
                var data = await _orderService.GetOrderSlotDetailByScheduleIdAsync(scheduleId);
                if (data == null)
                {
                    return NotFound(new { success = false, message = $"Không tìm th?y d? li?u cho ScheduleId: {scheduleId}" });
                }

                return Ok(new { success = true, message = "L?y chi ti?t gi? d?t thành công", data });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, message = "Có l?i x?y ra", error = ex.Message });
            }
        }
    }
}
