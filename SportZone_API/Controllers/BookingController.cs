using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SportZone_API.Models;
using SportZone_API.Services.Interfaces;
using SportZone.Shared.DTOs;
using SportZone_API.Repository.Interfaces;
using Microsoft.AspNetCore.Authorization;
using SportZone_API.Attributes;

namespace SportZone_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class BookingController : ControllerBase
    {
        private readonly IBookingService _bookingService;
        private readonly IOrderService _orderService;
        private readonly IOrderFieldIdService _orderFieldIdService;
        private readonly IFieldService _fieldService;
        public BookingController(IBookingService bookingService,
                                 IOrderService orderService,
                                 IOrderFieldIdService orderFieldIdService,
                                 IFieldService fieldService)
        {
            _bookingService = bookingService;
            _orderService = orderService;
            _orderFieldIdService = orderFieldIdService;
            _fieldService = fieldService;
        }

        [HttpPost("CreateBooking")]
        [AllowAnonymous]
        [RoleAuthorize("1,2,4")]
        public async Task<IActionResult> CreateBooking([FromBody] BookingCreateDTO bookingDto)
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

                var booking = await _bookingService.CreateBookingAsync(bookingDto);
                // T? d?ng t?o Order và OrderFieldId khi Booking thành công
                try
                {
                    // L?y booking entity d? truy?n cho OrderService
                    var bookingEntity = await _bookingService.GetBookingDetailAsync(booking.BookingId);
                    if (bookingEntity != null)
                    {
                        var fieldinfo = await _fieldService.GetFieldEntityByIdAsync(booking.FieldId);
                        var facilityId = fieldinfo?.FacId;
                        // T?o Order t? Booking
                        var bookingModel = new Booking
                        {
                            BookingId = booking.BookingId,
                            FieldId = booking.FieldId,
                            UId = booking.UserId,
                            GuestName = booking.GuestName,
                            GuestPhone = booking.GuestPhone,
                            CreateAt = booking.CreateAt,
                            Field = new Field { FacId = facilityId }
                        };

                        var order = await _orderService.CreateOrderFromBookingAsync(bookingModel, bookingDto.DiscountId);

                        // T?o OrderFieldId linking Order v?i Field
                        await _orderFieldIdService.CreateOrderFieldIdAsync(order.OrderId, booking.FieldId);
                    }
                }
                catch (Exception orderEx)
                {
                    Console.WriteLine($"L?i khi t?o Order/OrderFieldId: {orderEx.Message}");
                }
                return CreatedAtAction(nameof(GetBookingDetail), new { id = booking.BookingId }, new
                {
                    success = true,
                    message = "T?o booking thành công",
                    data = booking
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

        [HttpGet("GetBookingById/{id}")]
        [RoleAuthorize("3,2,4")]
        public async Task<IActionResult> GetBookingDetail(int id)
        {
            try
            {
                var booking = await _bookingService.GetBookingDetailAsync(id);
                if (booking == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm th?y booking"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "L?y chi ti?t booking thành công",
                    data = booking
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

        [HttpDelete("CancelBooking/{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> CancelBooking(int id)
        {
            try
            {
                var result = await _bookingService.CancelBookingAsync(id);
                if (!result)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm th?y booking ho?c không th? h?y"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "H?y booking thành công"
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
        [RoleAuthorize("1,2,3,4")]
        public async Task<IActionResult> GetUserBookings(int userId)
        {
            try
            {
                var bookings = await _bookingService.GetUserBookingsAsync(userId);
                if (bookings == null || !bookings.Any())
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm th?y booking cho khách hàng này"
                    });
                }
                return Ok(new
                {
                    success = true,
                    message = "L?y danh sách booking thành công",
                    data = bookings,
                    count = bookings.Count(),
                    usersId = userId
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
