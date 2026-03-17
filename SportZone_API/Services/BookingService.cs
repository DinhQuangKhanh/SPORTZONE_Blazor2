using Microsoft.AspNetCore.SignalR;
using SportZone.Shared.DTOs;
using SportZone_API.Hubs;
using SportZone_API.Models;
using SportZone_API.Repositories.Interfaces;
using SportZone_API.Repository.Interfaces;
using SportZone_API.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SportZone_API.Services
{
    public class BookingService : IBookingService
    {
        private readonly IBookingRepository _bookingRepository;
        private readonly IFieldRepository _fieldRepository;
        private readonly IHubContext<NotificationHub> _hubContext;

        public BookingService(IBookingRepository bookingRepository, IFieldRepository fieldRepository, IHubContext<NotificationHub> hubContext)
        {
            _bookingRepository = bookingRepository;
            _fieldRepository = fieldRepository;
            _hubContext = hubContext;
        }

        private DateTime CombineDateAndTime(DateOnly date, TimeOnly time)
        {
            return date.ToDateTime(time);
        }

        public async Task<BookingDetailDTO> CreateBookingAsync(BookingCreateDTO bookingDto)
        {
            try
            {
                var validation = await ValidateBookingRulesAsync(bookingDto);
                if (!validation.IsValid)
                    throw new ArgumentException(validation.ErrorMessage);
                var booking = await _bookingRepository.CreateBookingAsync(bookingDto, "Success");
                var detail = await _bookingRepository.GetBookingByIdAsync(booking.BookingId);
                if (detail == null)
                    throw new Exception("Không th? l?y thông tin booking v?a t?o");
                var field = await _fieldRepository.GetFieldByIdAsync(bookingDto.FieldId.Value);
                if (field != null)
                {
                    var facId = field.FacId;
                    var firstBookedSlot = detail.BookedSlots.FirstOrDefault();
                    if (firstBookedSlot != null)
                    {
                        var managerMessage = $"M?t booking m?i (ID: {detail.BookingId}) dã du?c t?o cho sân '{field.FieldName}' vào lúc {firstBookedSlot.StartTime.ToString("HH:mm")} ngày {firstBookedSlot.Date.ToString("dd-MM-yyyy")}.";
                        await _hubContext.Clients.Group($"facility-{facId}").SendAsync("ReceiveNotification", managerMessage);
                        await _hubContext.Clients.Group($"facility-{facId}").SendAsync("BookingCreated", detail);
                    }
                }
                if (detail.UserId.HasValue)
                {
                    var userMessage = $"Booking c?a b?n (ID: {detail.BookingId}) dã du?c xác nh?n thành công.";
                    await _hubContext.Clients.User(detail.UserId.Value.ToString()).SendAsync("ReceiveNotification", userMessage);
                }
                return detail;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi t?o booking: {ex.Message}", ex);
            }
        }

        public async Task<BookingDetailDTO?> GetBookingDetailAsync(int bookingId)
        {
            try
            {
                if (bookingId <= 0)
                    throw new ArgumentException("Booking ID không h?p l?");

                return await _bookingRepository.GetBookingByIdAsync(bookingId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y chi ti?t booking: {ex.Message}", ex);
            }
        }

        public async Task<bool> CancelBookingAsync(int bookingId)
        {
            try
            {
                if (bookingId <= 0)
                    throw new ArgumentException("Booking ID không h?p l?");

                var booking = await _bookingRepository.GetBookingEntityByIdAsync(bookingId);
                if (booking == null)
                    throw new KeyNotFoundException("Không tìm th?y booking v?i ID dã cho");

                var schedule = booking.FieldBookingSchedules?.FirstOrDefault();
                if (schedule?.Date.HasValue == true && schedule?.StartTime.HasValue == true)
                {
                    var bookingDateTime = CombineDateAndTime(schedule.Date.Value, schedule.EndTime.Value);
                    if (bookingDateTime.AddHours(-2) <= DateTime.Now)
                    {
                        throw new InvalidOperationException("Không th? h?y booking trong vòng 2 gi? tru?c gi? b?t d?u");
                    }
                }

                var isCancelled = await _bookingRepository.CancelBookingAsync(bookingId);
                if (isCancelled)
                {
                    var field = booking.FieldBookingSchedules?.FirstOrDefault()?.Field;
                    if (field != null)
                    {
                        var facId = field.FacId;
                        var managerMessage = $"Booking (ID: {bookingId}) cho sân '{field.FieldName}' dã du?c h?y.";
                        await _hubContext.Clients.Group($"facility-{facId}").SendAsync("ReceiveNotification", managerMessage);
                        await _hubContext.Clients.Group($"facility-{facId}").SendAsync("BookingCancelled", bookingId);
                    }
                    if (booking.UId.HasValue)
                    {
                        var userMessage = $"Booking (ID: {bookingId}) c?a b?n dã du?c h?y thành công.";
                        await _hubContext.Clients.User(booking.UId.Value.ToString()).SendAsync("ReceiveNotification", userMessage);
                    }
                }
                return isCancelled;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi h?y booking: {ex.Message}", ex);
            }
        }

        public async Task<IEnumerable<BookingResponseDTO>> GetUserBookingsAsync(int userId)
        {
            try
            {
                if (userId <= 0)
                    throw new ArgumentException("User ID không h?p l?");

                return await _bookingRepository.GetBookingsByUserAsync(userId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y booking c?a customer: {ex.Message}", ex);
            }
        }

        public async Task<(bool IsValid, string ErrorMessage)> ValidateBookingRulesAsync(BookingCreateDTO bookingDto)
        {
            try
            {

                if (!bookingDto.SelectedSlotIds.Any())
                    return (false, "Ph?i ch?n ít nh?t 1 slot th?i gian");

                if (!bookingDto.UserId.HasValue)
                {
                    if (string.IsNullOrWhiteSpace(bookingDto.GuestName))
                        return (false, "Tên khách là b?t bu?c cho booking khách l?");

                    if (string.IsNullOrWhiteSpace(bookingDto.GuestPhone))
                        return (false, "S? di?n tho?i là b?t bu?c cho booking khách l?");

                    if (!IsValidPhoneNumber(bookingDto.GuestPhone))
                        return (false, "S? di?n tho?i không h?p l?");
                }

                var slotsValidation = await _bookingRepository.ValidateSelectedSlotsAsync(
                    bookingDto.SelectedSlotIds,
                    bookingDto.FieldId,
                    bookingDto.FacilityId);
                if (!slotsValidation.IsValid)
                    return (false, slotsValidation.ErrorMessage);



                return (true, string.Empty);
            }
            catch (Exception ex)
            {
                return (false, $"L?i khi ki?m tra quy t?c booking: {ex.Message}");
            }
        }

        private bool IsValidPhoneNumber(string phoneNumber)
        {
            if (string.IsNullOrEmpty(phoneNumber))
                return false;
            var phonePattern = @"^[\+]?[0-9]?[\(\)\-\s\.]*[0-9]{8,15}$";
            return System.Text.RegularExpressions.Regex.IsMatch(phoneNumber, phonePattern);
        }

        public async Task<bool> CheckTimeSlotAvailabilityAsync(int fieldId, DateOnly date, TimeOnly startTime, TimeOnly endTime)
        {
            try
            {
                if (fieldId <= 0)
                    throw new ArgumentException("Field ID không h?p l?");

                if (startTime >= endTime)
                    throw new ArgumentException("Th?i gian b?t d?u ph?i nh? hon th?i gian k?t thúc");

                var bookingDateTime = CombineDateAndTime(date, startTime);
                if (bookingDateTime <= DateTime.Now)
                    throw new ArgumentException("Không th? ki?m tra th?i gian trong quá kh?");

                return await _bookingRepository.CheckTimeSlotAvailabilityAsync(fieldId, date, startTime, endTime);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi ki?m tra th?i gian tr?ng: {ex.Message}", ex);
            }
        }

        public async Task<ServiceResponse<decimal>> CalculateTotalAmount(CalculateAmountDTO calculateDto)
        {
            try
            {
                if (calculateDto.SelectedSlotIds == null || !calculateDto.SelectedSlotIds.Any())
                {
                    return new ServiceResponse<decimal>
                    {
                        Success = false,
                        Message = "Ph?i ch?n ít nh?t 1 slot th?i gian",
                        Data = 0
                    };
                }

                decimal totalAmount = 0;

                // Tính ti?n t? các slot dã ch?n
                foreach (var slotId in calculateDto.SelectedSlotIds)
                {
                    var slot = await _bookingRepository.GetFieldBookingScheduleByIdAsync(slotId);
                    if (slot != null && slot.Price.HasValue)
                    {
                        totalAmount += slot.Price.Value;
                    }
                }

                // Tính ti?n t? các d?ch v?
                if (calculateDto.ServiceIds != null && calculateDto.ServiceIds.Any())
                {
                    foreach (var serviceId in calculateDto.ServiceIds)
                    {
                        var service = await _bookingRepository.GetServiceByIdAsync(serviceId);
                        if (service != null && service.Price.HasValue)
                        {
                            totalAmount += service.Price.Value;
                        }
                    }
                }

                // Áp d?ng gi?m giá
                if (calculateDto.DiscountId.HasValue)
                {
                    var discount = await _bookingRepository.GetDiscountByIdAsync(calculateDto.DiscountId.Value);
                    if (discount != null && discount.DiscountPercentage.HasValue)
                    {
                        decimal discountAmount = totalAmount * (discount.DiscountPercentage.Value / 100);
                        totalAmount -= discountAmount;
                    }
                }

                return new ServiceResponse<decimal>
                {
                    Success = true,
                    Message = "Tính toán t?ng ti?n thành công",
                    Data = totalAmount
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<decimal>
                {
                    Success = false,
                    Message = $"L?i khi tính toán t?ng ti?n: {ex.Message}",
                    Data = 0
                };
            }
        }

        // Dictionary d? luu tr? thông tin pending bookings
        private static readonly Dictionary<string, PendingBookingInfo> _pendingBookings = new Dictionary<string, PendingBookingInfo>();
        private static readonly object _pendingLock = new object();

        public async Task<ServiceResponse<BookingDetailDTO>> CreatePendingBookingAsync(BookingCreateDTO bookingDto, string orderId)
        {
            try
            {
                // Validate business rules
                var validation = await ValidateBookingRulesAsync(bookingDto);
                if (!validation.IsValid)
                {
                    return new ServiceResponse<BookingDetailDTO>
                    {
                        Success = false,
                        Message = validation.ErrorMessage,
                        Data = null
                    };
                }

                // T?o booking v?i status Pending - s? d?ng bookingDto g?c
                var pendingBookingDto = new BookingCreateDTO
                {
                    SelectedSlotIds = bookingDto.SelectedSlotIds,
                    ServiceIds = bookingDto.ServiceIds,
                    DiscountId = bookingDto.DiscountId,
                    UserId = bookingDto.UserId,
                    GuestName = bookingDto.GuestName,
                    GuestPhone = bookingDto.GuestPhone,
                    Title = bookingDto.Title,
                    FieldId = bookingDto.FieldId,
                    FacilityId = bookingDto.FacilityId
                };

                // T?o booking v?i status Pending
                var booking = await _bookingRepository.CreateBookingAsync(pendingBookingDto, "Pending");

                // Luu thông tin pending booking
                var pendingInfo = new PendingBookingInfo
                {
                    OrderId = orderId,
                    BookingId = booking.BookingId,
                    CreatedAt = DateTime.Now,
                    ExpiresAt = DateTime.Now.AddMinutes(1) // H?t h?n sau 1 phút
                };

                lock (_pendingLock)
                {
                    _pendingBookings[orderId] = pendingInfo;
                    Console.WriteLine($"Ðã luu pending booking: OrderId={orderId}, BookingId={booking.BookingId}, ExpiresAt={pendingInfo.ExpiresAt}");
                }

              
                var detail = await _bookingRepository.GetBookingByIdAsync(booking.BookingId);
                return new ServiceResponse<BookingDetailDTO>
                {
                    Success = true,
                    Message = $"Ðã t?o booking t?m th?i v?i ID {booking.BookingId}. H?t h?n sau 5 phút.",
                    Data = detail ?? throw new Exception("Không th? l?y thông tin booking v?a t?o")
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<BookingDetailDTO>
                {
                    Success = false,
                    Message = $"L?i khi t?o booking t?m th?i: {ex.Message}",
                    Data = null
                };
            }
        }

        public async Task<bool> ConfirmBookingAsync(int bookingId)
        {
            try
            {
                
                var booking = await _bookingRepository.GetBookingEntityByIdAsync(bookingId);
                if (booking == null)
                    return false;

                // Update c? Status và StatusPayment thành Success khi thanh toán thành công
                booking.Status = "Success";
                booking.StatusPayment = "Success";
                await _bookingRepository.UpdateBookingAsync(booking);

                
                lock (_pendingLock)
                {
                    var orderId = _pendingBookings.FirstOrDefault(x => x.Value.BookingId == bookingId).Key;
                    if (!string.IsNullOrEmpty(orderId))
                    {
                        _pendingBookings.Remove(orderId);
                    }
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<bool> CancelPendingBookingAsync(int bookingId)
        {
            try
            {
                Console.WriteLine($"B?t d?u xóa booking {bookingId}...");
                
                
                var result = await _bookingRepository.DeleteBookingAsync(bookingId);
                
                Console.WriteLine($"K?t qu? xóa booking {bookingId}: {result}");

                
                lock (_pendingLock)
                {
                    var orderId = _pendingBookings.FirstOrDefault(x => x.Value.BookingId == bookingId).Key;
                    if (!string.IsNullOrEmpty(orderId))
                    {
                        _pendingBookings.Remove(orderId);
                        Console.WriteLine($"Ðã xóa pending booking v?i OrderId: {orderId}");
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"L?i khi xóa booking {bookingId}: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return false;
            }
        }

        public async Task CleanupExpiredPendingBookingsAsync()
        {
            try
            {
                List<PendingBookingInfo> expiredBookings;
                
                lock (_pendingLock)
                {
                    var now = DateTime.Now;
                    var expiredOrderIds = _pendingBookings
                        .Where(kvp => kvp.Value.ExpiresAt <= now)
                        .Select(kvp => kvp.Key)
                        .ToList();

                    expiredBookings = expiredOrderIds
                        .Select(orderId => _pendingBookings[orderId])
                        .ToList();

                    
                    foreach (var orderId in expiredOrderIds)
                    {
                        _pendingBookings.Remove(orderId);
                    }
                }

                Console.WriteLine($"Tìm th?y {expiredBookings.Count} booking h?t h?n c?n x? lý");

                
                foreach (var pendingInfo in expiredBookings)
                {
                    try
                    {
                        Console.WriteLine($"Ðang xóa booking {pendingInfo.BookingId} (OrderId: {pendingInfo.OrderId}) - H?t h?n lúc: {pendingInfo.ExpiresAt}");
                        
                        var result = await CancelPendingBookingAsync(pendingInfo.BookingId);
                        
                        if (result)
                        {
                            Console.WriteLine($"? Ðã xóa thành công booking {pendingInfo.BookingId} do h?t h?n thanh toán");
                        }
                        else
                        {
                            Console.WriteLine($"? Không th? xóa booking {pendingInfo.BookingId}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"? L?i khi h?y booking h?t h?n {pendingInfo.BookingId}: {ex.Message}");
                    }
                }

                if (expiredBookings.Any())
                {
                    Console.WriteLine($"? Ðã x? lý {expiredBookings.Count} booking h?t h?n");
                }
                else
                {
                    Console.WriteLine($"?? Không có booking nào h?t h?n t?i {DateTime.Now}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? L?i khi cleanup expired pending bookings: {ex.Message}");
            }
        }

        public async Task<List<PendingBookingDto>> GetPendingBookingsAsync()
        {
            lock (_pendingLock)
            {
                var now = DateTime.Now;
                var activeBookings = _pendingBookings.Values
                    .Where(p => p.ExpiresAt > now)
                    .Select(p => new PendingBookingDto
                    {
                        OrderId = p.OrderId,
                        BookingId = p.BookingId,
                        CreatedAt = p.CreatedAt,
                        ExpiresAt = p.ExpiresAt,
                        BookingData = null 
                    })
                    .ToList();
                
                Console.WriteLine($"Có {activeBookings.Count} pending bookings dang ho?t d?ng:");
                foreach (var booking in activeBookings)
                {
                    Console.WriteLine($"- OrderId: {booking.OrderId}, BookingId: {booking.BookingId}, ExpiresAt: {booking.ExpiresAt}");
                }
                
                return activeBookings;
            }
        }

        

        // Helper class d? luu tr? thông tin pending booking
        private class PendingBookingInfo
        {
            public string OrderId { get; set; } = string.Empty;
            public int BookingId { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime ExpiresAt { get; set; }
        }
    }
}
