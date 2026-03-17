using AutoMapper;
using SportZone.Shared.DTOs;
using SportZone_API.Models;
using SportZone_API.Repositories.Interfaces;
using SportZone_API.Services.Interfaces;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using SportZone_API.Repository.Interfaces;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SportZone_API.Hubs;

namespace SportZone_API.Services
{
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IBookingRepository _bookingRepository;
        private readonly IDiscountService _discountService;
        private readonly IMapper _mapper;
        private readonly SportZoneContext _context;
        private readonly IHubContext<NotificationHub> _hubContext;

        public OrderService(IOrderRepository orderRepository, IMapper mapper, SportZoneContext context, IBookingRepository bookingRepository, IDiscountService discountService, IHubContext<NotificationHub> hubContext)
        {
            _orderRepository = orderRepository;
            _mapper = mapper;
            _context = context;
            _bookingRepository = bookingRepository;
            _discountService = discountService;
            _hubContext = hubContext;
        }

        public async Task<OrderDTO> CreateOrderFromBookingAsync(Booking booking, int? discountId = null)
        {
            try
            {
                var fieldPrice = await CalculateBookingFieldPriceAsync(booking);
                var facId = booking.Field?.FacId ?? 1;
                var discountedFieldPrice = await _discountService.CalculateDiscountedPriceAsync(fieldPrice, discountId, facId);
                var orderCreateDto = new OrderCreateDTO
                {
                    BookingId = booking.BookingId,
                    UId = booking.UId,
                    FacId = facId,
                    DiscountId = discountId,
                    GuestName = booking.GuestName,
                    GuestPhone = booking.GuestPhone,
                    TotalPrice = discountedFieldPrice,
                    StatusPayment = "Pending",
                    CreateAt = booking.CreateAt ?? DateTime.Now
                };
                var order = await _orderRepository.CreateOrderFromBookingAsync(orderCreateDto);
                if (discountId.HasValue && discountedFieldPrice < fieldPrice)
                {
                    await _discountService.DecreaseDiscountQuantityAsync(discountId.Value);
                }
                var orderDto = await _orderRepository.GetOrderByIdAsync(order.OrderId);
                if (orderDto == null)
                    throw new Exception("Không th? l?y thông tin Order v?a t?o");
                var managerMessage = $"Ðon hàng m?i (ID: {orderDto.OrderId}) dã du?c t?o cho booking (ID: {booking.BookingId}).";
                var customerMessage = $"Ðon hàng c?a b?n (ID: {orderDto.OrderId}) dã du?c t?o thành công.";

                await _hubContext.Clients.Group($"facility-{facId}").SendAsync("ReceiveNotification", managerMessage);
                await _hubContext.Clients.Group($"facility-{facId}").SendAsync("OrderCreated", orderDto);
                if (orderDto.UId.HasValue)
                {
                    await _hubContext.Clients.User(orderDto.UId.Value.ToString()).SendAsync("ReceiveNotification", customerMessage);
                    await _hubContext.Clients.User(orderDto.UId.Value.ToString()).SendAsync("OrderCreated", orderDto);
                }
                return orderDto;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi t?o Order t? Booking: {ex.Message}", ex);
            }
        }

        public async Task<OrderDTO?> GetOrderByIdAsync(int orderId)
        {
            try
            {
                return await _orderRepository.GetOrderByIdAsync(orderId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y Order: {ex.Message}", ex);
            }
        }

        public async Task<OrderDTO?> GetOrderByBookingIdAsync(int bookingId)
        {
            try
            {
                return await _orderRepository.GetOrderByBookingIdAsync(bookingId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y Order theo BookingId: {ex.Message}", ex);
            }
        }

        public async Task<OrderDTO?> UpdateOrderContentPaymentAsync(int orderId, int option)
        {
            try
            {
                if (orderId <= 0)
                {
                    throw new ArgumentException("OrderId không h?p l?", nameof(orderId));
                }
                if (option < 1 || option > 2)
                {
                    throw new ArgumentException("Option ph?i là 1 ho?c 2", nameof(option));
                }
                return await _orderRepository.UpdateOrderContentPaymentAsync(orderId, option);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi c?p nh?t n?i dung thanh toán c?a Order: {ex.Message}", ex);
            }
        }

        private async Task<decimal> CalculateBookingFieldPriceAsync(Booking booking)
        {
            try
            {
                var bookedSlots = await _bookingRepository.GetBookedSlotsByBookingIdAsync(booking.BookingId);

                if (!bookedSlots.Any())
                {
                    throw new Exception($"Không tìm th?y slot nào cho booking ID {booking.BookingId}");
                }
                var totalAfterFirstDivision = bookedSlots.Sum(slot => (slot.Price ?? 0) / 2);
                var fieldPrice = totalAfterFirstDivision / 2;

                return fieldPrice;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi tính giá field cho booking: {ex.Message}", ex);
            }
        }

        public async Task<OwnerRevenueDTO> GetOwnerTotalRevenueAsync(int ownerId,
                                                                     DateTime? startDate = null,
                                                                     DateTime? endDate = null,
                                                                     int? facilityId = null)
        {
            try
            {
                if (ownerId <= 0)
                {
                    throw new ArgumentException("OwnerId không h?p l?", nameof(ownerId));
                }
                if (startDate.HasValue && endDate.HasValue && startDate > endDate)
                {
                    throw new ArgumentException("Ngày b?t d?u không th? l?n hon ngày k?t thúc");
                }
                if (facilityId.HasValue && facilityId <= 0)
                {
                    throw new ArgumentException("FacilityId không h?p l?", nameof(facilityId));
                }
                return await _orderRepository.GetOwnerTotalRevenueAsync(ownerId, startDate, endDate, facilityId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y doanh thu c?a ch? sân: {ex.Message}", ex);
            }
        }

        public async Task<OrderDetailByScheduleDTO?> GetOrderByScheduleIdAsync(int scheduleId)
        {
            try
            {
                return await _orderRepository.GetOrderByScheduleIdAsync(scheduleId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y thông tin Order theo ScheduleId: {ex.Message}", ex);
            }
        }

        public async Task<OrderSlotDetailDTO?> GetOrderSlotDetailByScheduleIdAsync(int scheduleId)
        {
            try
            {
                return await _orderRepository.GetOrderSlotDetailByScheduleIdAsync(scheduleId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y thông tin slot theo ScheduleId: {ex.Message}", ex);
            }
        }
    }
}
