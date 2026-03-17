using AutoMapper;
using SportZone.Shared.DTOs;
using SportZone_API.Models;
using SportZone_API.Repositories.Interfaces;
using SportZone_API.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.AspNetCore.SignalR;
using SportZone_API.Hubs;
using Microsoft.AspNetCore.Http; 

namespace SportZone_API.Services
{
    public class FieldBookingScheduleService : IFieldBookingScheduleService
    {
        private readonly IFieldBookingScheduleRepository _scheduleRepository;
        private readonly IFieldPricingService _fieldPricingService;
        private readonly IFieldRepository _fieldRepository;
        private readonly IFacilityRepository _facilityRepository;
        private readonly IMapper _mapper;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly IHttpContextAccessor _httpContextAccessor; 
        private static readonly TimeSpan FixedSlotDuration = TimeSpan.FromMinutes(30);

        public FieldBookingScheduleService(
            IFieldBookingScheduleRepository scheduleRepository,
            IFieldPricingService fieldPricingService,
            IFieldRepository fieldRepository,
            IFacilityRepository facilityRepository,
            IMapper mapper,
            IHubContext<NotificationHub> hubContext,
            IHttpContextAccessor httpContextAccessor)
        {
            _scheduleRepository = scheduleRepository;
            _fieldPricingService = fieldPricingService;
            _fieldRepository = fieldRepository;
            _facilityRepository = facilityRepository;
            _mapper = mapper;
            _hubContext = hubContext;
            _httpContextAccessor = httpContextAccessor; // Kh?i t?o HttpContextAccessor
        }

        // L?y UserId t? HttpContext
        private string? GetCurrentUserId()
        {
            // L?y HttpContext
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null)
            {
                return null;
            }

            // L?y User Id t? Claims c?a HttpContext
            // Gi? s? UserId du?c luu trong claim "sub" (standard) ho?c ClaimTypes.NameIdentifier
            var userId = httpContext.User.Claims.FirstOrDefault(c => c.Type == "sub")?.Value;
            return userId;
        }

        public async Task<IEnumerable<FieldBookingScheduleDto>> GetAllFieldBookingSchedulesAsync()
        {
            var schedules = await _scheduleRepository.GetAllSchedulesAsync();
            return _mapper.Map<IEnumerable<FieldBookingScheduleDto>>(schedules);
        }

        public async Task<FieldBookingScheduleDto?> GetFieldBookingScheduleByIdAsync(int id)
        {
            var schedule = await _scheduleRepository.GetScheduleByIdAsync(id);
            return _mapper.Map<FieldBookingScheduleDto>(schedule);
        }

        public async Task<ScheduleGenerationResponseDto> GenerateFieldBookingSchedulesAsync(FieldBookingScheduleGenerateDto generateDto)
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.Now);
            if (generateDto.StartDate < today)
            {
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = "Ngày b?t d?u không du?c ? trong quá kh?."
                };
            }
            if (generateDto.StartDate > generateDto.EndDate)
            {
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = "Ngày b?t d?u ph?i nh? hon ho?c b?ng ngày k?t thúc."
                };
            }

            var field = await _fieldRepository.GetFieldByIdAsync(generateDto.FieldId);
            if (field == null)
            {
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = "Không tìm th?y sân."
                };
            }

            var facility = await _facilityRepository.GetByIdAsync(field.FacId.Value);
            if (facility == null)
            {
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = "Không tìm th?y co s?."
                };
            }

            TimeOnly dailyStartTime = generateDto.DailyStartTime;
            TimeOnly dailyEndTime = generateDto.DailyEndTime;

            if (dailyStartTime < facility.OpenTime.Value)
            {
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = $"Th?i gian b?t d?u trong ngày ({dailyStartTime.ToString(@"HH\:mm")}) không du?c nh? hon th?i gian m? c?a c?a co s? ({facility.OpenTime.Value.ToString(@"HH\:mm")})."
                };
            }

            if (dailyEndTime > facility.CloseTime.Value)
            {
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = $"Th?i gian k?t thúc trong ngày ({dailyEndTime.ToString(@"HH\:mm")}) không du?c l?n hon th?i gian dóng c?a c?a co s? ({facility.CloseTime.Value.ToString(@"HH\:mm")})."
                };
            }

            if (dailyStartTime >= dailyEndTime)
            {
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = "Th?i gian b?t d?u trong ngày ph?i nh? hon th?i gian k?t thúc trong ngày."
                };
            }

            var schedulesToAdd = new List<FieldBookingSchedule>();
            var pricingConfigsForField = (await _fieldPricingService.GetFieldPricingsByFieldIdAsync(generateDto.FieldId)).ToList();

            var existingSchedules = (await _scheduleRepository.GetAllSchedulesAsync())
                                         .Where(s => s.FieldId == generateDto.FieldId &&
                                                     s.Date >= generateDto.StartDate &&
                                                     s.Date <= generateDto.EndDate)
                                         .ToList();

            var duplicateEntriesFound = new List<string>();
            var duplicateDates = new HashSet<DateOnly>();

            DateOnly currentDate = generateDto.StartDate;
            while (currentDate <= generateDto.EndDate)
            {
                DateOnly todayLocal = DateOnly.FromDateTime(DateTime.Now);
                if (currentDate < todayLocal)
                {
                    currentDate = currentDate.AddDays(1);
                    continue;
                }

                TimeOnly slotStartTime = dailyStartTime;
                while (slotStartTime < dailyEndTime)
                {
                    TimeOnly slotEndTime = slotStartTime.Add(FixedSlotDuration);

                    if (slotEndTime > dailyEndTime)
                    {
                        if ((dailyEndTime - slotStartTime) < FixedSlotDuration)
                        {
                            break;
                        }
                        slotEndTime = dailyEndTime;
                    }

                    if (currentDate == todayLocal)
                    {
                        TimeOnly currentTime = TimeOnly.FromDateTime(DateTime.Now);
                        if (slotEndTime <= currentTime)
                        {
                            slotStartTime = slotEndTime;
                            continue;
                        }
                    }

                    bool scheduleExists = existingSchedules.Any(s =>
                        s.Date == currentDate &&
                        s.StartTime == slotStartTime &&
                        s.EndTime == slotEndTime &&
                        s.FieldId == generateDto.FieldId
                    );

                    if (!scheduleExists)
                    {
                        decimal slotPrice = CalculatePriceForSlot(slotStartTime, pricingConfigsForField);
                        schedulesToAdd.Add(new FieldBookingSchedule
                        {
                            FieldId = generateDto.FieldId,
                            Date = currentDate,
                            StartTime = slotStartTime,
                            EndTime = slotEndTime,
                            Price = slotPrice,
                            Status = "Available",
                            Notes = generateDto.Notes
                        });
                    }
                    else
                    {
                        duplicateEntriesFound.Add($"Slot {currentDate.ToShortDateString()} t? {slotStartTime.ToString(@"HH\:mm")} d?n {slotEndTime.ToString(@"HH\:mm")}");
                        duplicateDates.Add(currentDate);
                    }
                    slotStartTime = slotEndTime;
                }
                currentDate = currentDate.AddDays(1);
            }

            if (duplicateEntriesFound.Any())
            {
                var duplicateDatesList = duplicateDates.OrderBy(d => d).ToList();
                string message;

                if (duplicateDatesList.Count == 1)
                {
                    message = $"Không th? t?o l?ch. Ngày {duplicateDatesList[0].ToShortDateString()} dã có l?ch d?t. Vui lòng ki?m tra l?i.";
                }
                else if (duplicateDatesList.Count > 1)
                {
                    var dateRanges = new List<string>();
                    DateOnly rangeStart = duplicateDatesList[0];
                    DateOnly rangeEnd = duplicateDatesList[0];

                    for (int i = 1; i < duplicateDatesList.Count; i++)
                    {
                        if (duplicateDatesList[i] == rangeEnd.AddDays(1))
                        {
                            rangeEnd = duplicateDatesList[i];
                        }
                        else
                        {
                            if (rangeStart == rangeEnd)
                            {
                                dateRanges.Add(rangeStart.ToShortDateString());
                            }
                            else
                            {
                                dateRanges.Add($"{rangeStart.ToShortDateString()} d?n {rangeEnd.ToShortDateString()}");
                            }
                            rangeStart = duplicateDatesList[i];
                            rangeEnd = duplicateDatesList[i];
                        }
                    }
                    if (rangeStart == rangeEnd)
                    {
                        dateRanges.Add(rangeStart.ToShortDateString());
                    }
                    else
                    {
                        dateRanges.Add($"{rangeStart.ToShortDateString()} d?n {rangeEnd.ToShortDateString()}");
                    }
                    message = $"Không th? t?o l?ch. Các ngày sau dã có l?ch d?t: {string.Join("; ", dateRanges)}. Vui lòng ki?m tra l?i.";
                }
                else
                {
                    message = "Ðã x?y ra l?i không xác d?nh khi ki?m tra trùng l?p l?ch.";
                }

                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = message
                };
            }

            if (!schedulesToAdd.Any())
            {
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = "Không có l?ch h?p l? nào du?c t?o ra. Vui lòng ki?m tra các tham s? d?u vào và d?m b?o không có l?ch nào dã ? trong quá kh? ho?c trùng l?p, ho?c không n?m trong gi? ho?t d?ng c?a co s?."
                };
            }

            await _scheduleRepository.AddRangeSchedulesAsync(schedulesToAdd);

            // L?y ID ngu?i dùng hi?n t?i
            var currentUserId = GetCurrentUserId();
            if (currentUserId != null)
            {
                // G?i thông báo tr?c ti?p d?n ngu?i dùng hi?n t?i
                await _hubContext.Clients.User(currentUserId).SendAsync("ReceiveNotification", $"Ðã t?o thành công {schedulesToAdd.Count} l?ch cho sân '{field.FieldName}' t? {generateDto.StartDate.ToShortDateString()} d?n {generateDto.EndDate.ToShortDateString()}.");
            }

            return new ScheduleGenerationResponseDto
            {
                IsSuccess = true,
                Message = $"Ðã t?o thành công {schedulesToAdd.Count} l?ch cho sân {generateDto.FieldId} t? {generateDto.StartDate.ToShortDateString()} d?n {generateDto.EndDate.ToShortDateString()}."
            };
        }

        private decimal CalculatePriceForSlot(TimeOnly slotCurrentTime, List<FieldPricingDto> pricingConfigs)
        {
            var matchedConfig = pricingConfigs
                .FirstOrDefault(pc =>
                    slotCurrentTime >= pc.StartTime &&
                    slotCurrentTime < pc.EndTime);
            if (matchedConfig != null)
            {
                return matchedConfig.Price;
            }
            return 0m;
        }

        public async Task<ScheduleGenerationResponseDto> UpdateGeneratedFieldBookingSchedulesAsync(FieldBookingScheduleUpdateGenerateDto updateDto)
        {
            // 1. Validate
            if (updateDto.StartDate > updateDto.EndDate)
            {
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = "Ngày b?t d?u ph?i nh? hon ho?c b?ng ngày k?t thúc."
                };
            }

            var existingSchedules = (await _scheduleRepository.GetSchedulesByFieldAndDateRangeAsync(updateDto.FieldId, updateDto.StartDate, updateDto.EndDate)).ToList();

            if (!existingSchedules.Any())
            {
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = "Không tìm th?y l?ch d?t sân nào d? c?p nh?t trong kho?ng th?i gian dã ch?n."
                };
            }

            var schedulesWithBooking = existingSchedules.Where(s => s.BookingId.HasValue).ToList();
            if (schedulesWithBooking.Any())
            {
                var bookingDates = schedulesWithBooking.Select(s => s.Date).Distinct().OrderBy(d => d).ToList();
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = $"Không th? c?p nh?t. Ðã có booking trên các ngày: {string.Join(", ", bookingDates.Select(d => $"{d:dd/MM/yyyy}"))}."
                };
            }

            // Ki?m tra gi? ho?t d?ng c?a co s? và các ràng bu?c khác
            var field = await _fieldRepository.GetFieldByIdAsync(updateDto.FieldId);
            if (field == null)
            {
                return new ScheduleGenerationResponseDto { IsSuccess = false, Message = "Không tìm th?y sân." };
            }
            var facility = await _facilityRepository.GetByIdAsync(field.FacId.Value);
            if (facility == null)
            {
                return new ScheduleGenerationResponseDto { IsSuccess = false, Message = "Không tìm th?y co s?." };
            }
            if (updateDto.DailyStartTime < facility.OpenTime.Value)
            {
                return new ScheduleGenerationResponseDto { IsSuccess = false, Message = $"Th?i gian b?t d?u trong ngày ({updateDto.DailyStartTime.ToString(@"HH\:mm")}) không du?c nh? hon th?i gian m? c?a c?a co s? ({facility.OpenTime.Value.ToString(@"HH\:mm")})." };
            }
            if (updateDto.DailyEndTime > facility.CloseTime.Value)
            {
                return new ScheduleGenerationResponseDto { IsSuccess = false, Message = $"Th?i gian k?t thúc trong ngày ({updateDto.DailyEndTime.ToString(@"HH\:mm")}) không du?c l?n hon th?i gian dóng c?a c?a co s? ({facility.CloseTime.Value.ToString(@"HH\:mm")})." };
            }
            if (updateDto.DailyStartTime >= updateDto.DailyEndTime)
            {
                return new ScheduleGenerationResponseDto { IsSuccess = false, Message = "Th?i gian b?t d?u trong ngày ph?i nh? hon th?i gian k?t thúc trong ngày." };
            }

            // 2. Xóa các l?ch hi?n có (không có booking)
            await _scheduleRepository.DeleteRangeSchedulesAsync(existingSchedules);

            // 3. T?o l?i các l?ch m?i v?i th?i gian c?p nh?t
            var generateDto = new FieldBookingScheduleGenerateDto
            {
                FieldId = updateDto.FieldId,
                StartDate = updateDto.StartDate,
                EndDate = updateDto.EndDate,
                DailyStartTime = updateDto.DailyStartTime,
                DailyEndTime = updateDto.DailyEndTime,
                Notes = updateDto.Notes
            };

            var generateResponse = await GenerateFieldBookingSchedulesAsync(generateDto);

            if (!generateResponse.IsSuccess)
            {
                // Có l?i x?y ra trong quá trình t?o l?i l?ch.
                return generateResponse;
            }

            // 4. G?i thông báo
            var currentUserId = GetCurrentUserId();
            if (currentUserId != null && field != null)
            {
                await _hubContext.Clients.User(currentUserId).SendAsync(
                    "ReceiveNotification",
                    $"Ðã c?p nh?t thành công l?ch cho sân '{field.FieldName}' t? {updateDto.StartDate:dd/MM/yyyy} d?n {updateDto.EndDate:dd/MM/yyyy}."
                );
            }

            return new ScheduleGenerationResponseDto
            {
                IsSuccess = true,
                Message = $"Ðã c?p nh?t thành công l?ch d?t sân."
            };
        }

        public async Task<ScheduleGenerationResponseDto> DeleteGeneratedFieldBookingSchedulesAsync(FieldBookingScheduleDeleteGenerateDto deleteDto)
        {
            // 1. Validate
            if (deleteDto.StartDate > deleteDto.EndDate)
            {
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = "Ngày b?t d?u ph?i nh? hon ho?c b?ng ngày k?t thúc."
                };
            }

            var schedulesToDelete = (await _scheduleRepository.GetAllSchedulesAsync())
                .Where(s => s.FieldId == deleteDto.FieldId &&
                            s.Date >= deleteDto.StartDate &&
                            s.Date <= deleteDto.EndDate)
                .ToList();

            if (!schedulesToDelete.Any())
            {
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = "Không tìm th?y l?ch d?t sân nào d? xóa trong kho?ng th?i gian dã ch?n."
                };
            }

            var schedulesWithBooking = schedulesToDelete.Where(s => s.BookingId.HasValue).ToList();
            if (schedulesWithBooking.Any())
            {
                var bookingDates = schedulesWithBooking.Select(s => s.Date).Distinct().OrderBy(d => d).ToList();
                return new ScheduleGenerationResponseDto
                {
                    IsSuccess = false,
                    Message = $"Không th? xóa. Ðã có booking trên các ngày: {string.Join(", ", bookingDates.Select(d => $"{d:dd/MM/yyyy}"))}."
                };
            }

            // 2. Xóa các l?ch
            await _scheduleRepository.DeleteRangeSchedulesAsync(schedulesToDelete); // Gi? s? có method này

            // 3. G?i thông báo
            var currentUserId = GetCurrentUserId();
            if (currentUserId != null)
            {
                var field = await _fieldRepository.GetFieldByIdAsync(deleteDto.FieldId);
                await _hubContext.Clients.User(currentUserId).SendAsync(
                    "ReceiveNotification",
                    $"Ðã xóa thành công {schedulesToDelete.Count} l?ch cho sân '{field?.FieldName}' t? {deleteDto.StartDate:dd/MM/yyyy} d?n {deleteDto.EndDate:dd/MM/yyyy}."
                );
            }

            return new ScheduleGenerationResponseDto
            {
                IsSuccess = true,
                Message = $"Ðã xóa thành công {schedulesToDelete.Count} l?ch d?t sân."
            };
        }

        public async Task<ServiceResponse<FieldBookingScheduleByDateDto>> GetSchedulesByFacilityAndDateAsync(int facilityId, DateOnly date)
        {
            var response = new ServiceResponse<FieldBookingScheduleByDateDto>();
            try
            {
                var result = await _scheduleRepository.GetSchedulesByFacilityAndDateAsync(facilityId, date);
                response.Data = result;
                response.Success = true;
                response.Message = $"L?y l?ch d?t sân thành công cho facility {result.FacilityName} ngày {date:dd/MM/yyyy}";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
            }

            return response;
        }
    }
}
