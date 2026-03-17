using Microsoft.EntityFrameworkCore;
using SportZone_API.Models;
using SportZone.Shared.DTOs;
using SportZone_API.Repository.Interfaces;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using SportZone_API.Helpers;

namespace SportZone_API.Repository
{
    public class BookingRepository : IBookingRepository
    {
        private readonly SportZoneContext _context;
        private readonly IMapper _mapper;

        public BookingRepository(SportZoneContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<Booking> CreateBookingAsync(BookingCreateDTO bookingDto, string? statusPayment = null)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Validate input
                ValidateBookingInput(bookingDto);

                // Validate selected slots v?i filter constraints
                var slotsValidation = await ValidateSelectedSlotsAsync(
                    bookingDto.SelectedSlotIds,
                    bookingDto.FieldId,
                    bookingDto.FacilityId);
                if (!slotsValidation.IsValid)
                    throw new ArgumentException(slotsValidation.ErrorMessage);

                // L?y th�ng tin c�c slots du?c ch?n
                var selectedSlots = await _context.FieldBookingSchedules
                    .Include(s => s.Field)
                        .ThenInclude(f => f.Fac)
                    .Where(s => bookingDto.SelectedSlotIds.Contains(s.ScheduleId))
                    .ToListAsync();

                if (selectedSlots.Count != bookingDto.SelectedSlotIds.Count)
                    throw new ArgumentException("M?t ho?c nhi?u slot kh�ng t?n t?i ho?c kh�ng h?p l?");

                // L?y th�ng tin slot d?u ti�n d? l�m reference cho booking
                var firstSlot = selectedSlots.First();
                var lastSlot = selectedSlots.Last();
                // Ki?m tra field c� t?n t?i v� cho ph�p booking kh�ng
                var field = firstSlot.Field;
                if (field == null)
                    throw new ArgumentException($"S�n v?i ID {firstSlot.FieldId} kh�ng t?n t?i");

                if (field.IsBookingEnable != true)
                    throw new ArgumentException($"S�n '{field.FieldName}' kh�ng cho ph�p d?t ch?");

                if (field.Fac == null)
                    throw new ArgumentException($"S�n '{field.FieldName}' kh�ng c� th�ng tin co s?");

                var booking = new Booking
                {
                    FieldId = firstSlot.FieldId ?? 0,
                    UId = bookingDto.UserId,
                    Title = bookingDto.Title,
                    Date = firstSlot.Date,
                    StartTime = firstSlot.StartTime,
                    EndTime = lastSlot.EndTime,
                    Status = statusPayment ?? "Pending",
                    StatusPayment = statusPayment ?? "Pending",
                    CreateAt = DateTime.Now,
                    GuestName = bookingDto.UserId.HasValue ? null : bookingDto.GuestName,
                    GuestPhone = bookingDto.UserId.HasValue ? null : bookingDto.GuestPhone
                };

                _context.Bookings.Add(booking);
                await _context.SaveChangesAsync();

                // Update t?t c? c�c slots v?i BookingId
                foreach (var slot in selectedSlots)
                {
                    slot.BookingId = booking.BookingId;
                    slot.Status = "Booked";
                    if (string.IsNullOrEmpty(slot.Notes))
                    {
                        slot.Notes = bookingDto.Notes; 
                    }
                }

                _context.FieldBookingSchedules.UpdateRange(selectedSlots);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return booking;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                var detailMessage = $"L?i khi t?o booking: {ex.Message}";
                if (ex.InnerException != null)
                    detailMessage += $" | Inner: {ex.InnerException.Message}";
                if (ex.InnerException?.InnerException != null)
                    detailMessage += $" | Inner2: {ex.InnerException.InnerException.Message}";

                throw new Exception(detailMessage, ex);
            }
        }

        public async Task<(bool IsValid, string ErrorMessage)> ValidateSelectedSlotsAsync(List<int> selectedSlotIds,
                                                                                                int? fieldId = null, 
                                                                                               int? facilityId = null)
        {
            try
            {
                if (!selectedSlotIds.Any())
                    return (false, "Ph?i ch?n �t nh?t 1 slot th?i gian");

                var slots = await _context.FieldBookingSchedules
                    .Include(s => s.Field)
                        .ThenInclude(f => f.Category)
                    .Include(s => s.Field)
                        .ThenInclude(f => f.Fac)
                    .Where(s => selectedSlotIds.Contains(s.ScheduleId))
                    .ToListAsync();

                if (slots.Count != selectedSlotIds.Count)
                    return (false, "M?t ho?c nhi?u slot kh�ng t?n t?i");

                var unavailableSlots = slots.Where(s => s.Status != "Available").ToList();
                if (unavailableSlots.Any())
                    return (false, $"C� {unavailableSlots.Count} slot kh�ng kh? d?ng (Booked)");

                var dates = slots.Select(s => s.Date).Distinct().ToList();
                if (dates.Count > 1)
                    return (false, "T?t c? c�c slot ph?i c�ng ng�y");

                if (fieldId.HasValue)
                {
                    var wrongFieldSlots = slots.Where(s => s.FieldId != fieldId.Value).ToList();
                    if (wrongFieldSlots.Any())
                        return (false, $"T?t c? c�c slot ph?i thu?c s�n v?i ID {fieldId.Value}");
                }
                else
                {
                    // N?u kh�ng ch? d?nh FieldId, check t?t c? slots c�ng facility
                    var facilityIds = slots.Select(s => s.Field?.FacId).Distinct().ToList();
                    if (facilityIds.Count > 1)
                        return (false, "T?t c? c�c slot ph?i thu?c c�ng m?t co s?");
                }

                // Validate FacilityId n?u du?c ch? d?nh
                if (facilityId.HasValue)
                {
                    var wrongFacilitySlots = slots.Where(s => s.Field?.FacId != facilityId.Value).ToList();
                    if (wrongFacilitySlots.Any())
                        return (false, $"T?t c? c�c slot ph?i thu?c co s? v?i ID {facilityId.Value}");
                }

                // Check kh�ng c� slot n�o trong qu� kh?
                var currentDate = DateOnly.FromDateTime(DateTime.Now);
                var currentTime = TimeOnly.FromDateTime(DateTime.Now);

                foreach (var slot in slots)
                {
                    if (slot.Date < currentDate ||
                        (slot.Date == currentDate && slot.StartTime < currentTime))
                    {
                        return (false, "Kh�ng th? d?t s�n trong qu� kh?");
                    }
                }

                return (true, string.Empty);
            }
            catch (Exception ex)
            {
                return (false, $"L?i khi ki?m tra slots: {ex.Message}");
            }
        }
        public async Task<BookingDetailDTO?> GetBookingByIdAsync(int bookingId)
        {
            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.Field)
                        .ThenInclude(f => f.Fac)
                    .Include(b => b.Field)
                        .ThenInclude(f => f.Category)
                    .Include(b => b.Field)
                        .ThenInclude(f => f.FieldPricings)
                    .Include(b => b.UIdNavigation)
                        .ThenInclude(u => u.Customer)
                    .Include(b => b.Orders)
                        .ThenInclude(o => o.OrderServices)
                            .ThenInclude(os => os.Service)
                    .Include(b => b.Orders)
                        .ThenInclude(o => o.Discount)
                    .Include(b => b.FieldBookingSchedules)
                        .ThenInclude(s => s.Field)
                    .FirstOrDefaultAsync(b => b.BookingId == bookingId);

                if (booking == null)
                    return null;

                return BookingMapper.MapToBookingDetailDTO(booking);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y chi ti?t booking: {ex.Message}", ex);
            }
        }

        public async Task<Booking?> GetBookingEntityByIdAsync(int bookingId)
        {
            try
            {
                return await _context.Bookings
                    .Include(b => b.Field)
                    .FirstOrDefaultAsync(b => b.BookingId == bookingId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y booking entity: {ex.Message}", ex);
            }
        }

        public async Task<IEnumerable<FieldBookingSchedule>> GetBookedSlotsByBookingIdAsync(int bookingId)
        {
            try
            {
                var bookedSlots = await _context.FieldBookingSchedules
                    .Where(s => s.BookingId == bookingId)
                    .ToListAsync();

                return bookedSlots;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y danh s�ch slot d� book: {ex.Message}", ex);
            }
        }

        private void ValidateBookingInput(BookingCreateDTO bookingDto)
        {

            // Validate selected slots
            if (!bookingDto.SelectedSlotIds.Any())
                throw new ArgumentException("Ph?i ch?n �t nh?t 1 slot th?i gian");

            // Validate user vs guest
            if (!bookingDto.UserId.HasValue)
            {
                // Ch? y�u c?u th�ng tin guest khi kh�ng c� customer
                if (string.IsNullOrEmpty(bookingDto.GuestName) || string.IsNullOrEmpty(bookingDto.GuestPhone))
                    throw new ArgumentException("C?n c� th�ng tin guest (t�n v� s? di?n tho?i) khi kh�ng c� user");
            }
            // N?u c� UserId th� s? d?ng th�ng tin user, b? qua guest info
        }

        public async Task<bool> CheckTimeSlotAvailabilityAsync(int fieldId, DateOnly date, TimeOnly startTime, TimeOnly endTime)
        {
            try
            {
                // Ki?m tra slot trong Field_booking_schedule c� available kh�ng
                var existingSlot = await _context.FieldBookingSchedules
                    .FirstOrDefaultAsync(s => s.FieldId == fieldId &&
                                             s.Date == date &&
                                             s.StartTime == startTime &&
                                             s.EndTime == endTime);

                // N?u kh�ng c� slot n�o th� kh�ng available
                if (existingSlot == null)
                    return false;

                // Slot available n?u chua c� BookingId ho?c Status l� Available
                return existingSlot.BookingId == null || existingSlot.Status == "Available";
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi ki?m tra slot availability: {ex.Message}", ex);
            }
        }

        public async Task<bool> CancelBookingAsync(int bookingId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            // Check Slot dddddd
            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.Orders)
                    .FirstOrDefaultAsync(b => b.BookingId == bookingId);
                if (booking == null)
                {
                    return false;
                }
                booking.Status = "Cancelled";
                booking.StatusPayment = "Cancelled";

                var scheduleSlots = await _context.FieldBookingSchedules
                    .Where(s => s.BookingId == bookingId)
                    .ToListAsync();
                foreach (var slot in scheduleSlots)
                {
                    slot.BookingId = null;
                    slot.Status = "Available";
                    slot.Notes = null;
                }

                _context.FieldBookingSchedules.UpdateRange(scheduleSlots);
                _context.Bookings.Update(booking);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception(ex.Message);
            }
        }

        public async Task<bool> DeleteBookingAsync(int bookingId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.Orders)
                    .FirstOrDefaultAsync(b => b.BookingId == bookingId);
                if (booking == null)
                {
                    return false;
                }

                // Gi?i ph�ng slots
                var scheduleSlots = await _context.FieldBookingSchedules
                    .Where(s => s.BookingId == bookingId)
                    .ToListAsync();
                foreach (var slot in scheduleSlots)
                {
                    slot.BookingId = null;
                    slot.Status = "Available";
                    slot.Notes = null;
                }

                // X�a booking ho�n to�n
                _context.FieldBookingSchedules.UpdateRange(scheduleSlots);
                _context.Bookings.Remove(booking);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception(ex.Message);
            }
        }

        public async Task<IEnumerable<BookingResponseDTO>> GetBookingsByUserAsync(int userId)
        {
            try
            {
                var bookings = await _context.Bookings
                    .Include(b => b.Field)
                        .ThenInclude(f => f.Fac)
                    .Include(b => b.Field)
                        .ThenInclude(f => f.FieldPricings)
                    .Include(b => b.UIdNavigation)
                        .ThenInclude(u => u.Customer)
                    .Include(b => b.FieldBookingSchedules)
                    .Include(b => b.Orders)
                    .Where(b => b.UId == userId)
                    .OrderByDescending(b => b.CreateAt)
                    .ToListAsync();

                return bookings.Select(BookingMapper.MapToBookingResponseDTO);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y booking theo user: {ex.Message}", ex);
            }
        }

        public async Task<FieldBookingSchedule?> GetFieldBookingScheduleByIdAsync(int scheduleId)
        {
            try
            {
                return await _context.FieldBookingSchedules
                    .Include(s => s.Field)
                    .FirstOrDefaultAsync(s => s.ScheduleId == scheduleId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y FieldBookingSchedule: {ex.Message}", ex);
            }
        }

        public async Task<Service?> GetServiceByIdAsync(int serviceId)
        {
            try
            {
                return await _context.Services
                    .FirstOrDefaultAsync(s => s.ServiceId == serviceId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y Service: {ex.Message}", ex);
            }
        }

        public async Task<Discount?> GetDiscountByIdAsync(int discountId)
        {
            try
            {
                return await _context.Discounts
                    .FirstOrDefaultAsync(d => d.DiscountId == discountId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y Discount: {ex.Message}", ex);
            }
        }

        public async Task<bool> UpdateBookingAsync(Booking booking)
        {
            try
            {
                _context.Bookings.Update(booking);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi c?p nh?t booking: {ex.Message}", ex);
            }
        }
    }
}
