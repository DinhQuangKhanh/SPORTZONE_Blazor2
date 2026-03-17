using SportZone.Shared.DTOs;
using SportZone_API.Models;
using System.Linq;

namespace SportZone_API.Helpers;

public static class BookingMapper
{
    public static BookingResponseDTO MapToBookingResponseDTO(Booking booking)
    {
        var schedule = booking.FieldBookingSchedules?.FirstOrDefault();

        decimal? fieldPrice = null;
        if (booking.StartTime.HasValue && booking.EndTime.HasValue && booking.Field?.FieldPricings != null)
        {
            var pricing = booking.Field.FieldPricings.FirstOrDefault(p =>
                p.StartTime == booking.StartTime.Value &&
                p.EndTime == booking.EndTime.Value);
            fieldPrice = pricing?.Price;
        }

        return new BookingResponseDTO
        {
            BookingId = booking.BookingId,
            FieldId = booking.FieldId,
            FieldName = booking.Field?.FieldName,
            FacilityName = booking.Field?.Fac?.Name,
            FacilityAddress = booking.Field?.Fac?.Address,
            UserId = booking.UId,
            CustomerName = booking.UIdNavigation?.Customer?.Name,
            Title = booking.Title,
            Date = booking.Date,
            StartTime = booking.StartTime,
            EndTime = booking.EndTime,
            Status = booking.Status,
            StatusPayment = booking.StatusPayment,
            CreateAt = booking.CreateAt,
            GuestName = booking.GuestName,
            GuestPhone = booking.GuestPhone,
            FieldPrice = fieldPrice,
            TotalAmount = booking.Orders?.FirstOrDefault()?.TotalPrice,
            Notes = schedule?.Notes
        };
    }

    public static BookingDetailDTO MapToBookingDetailDTO(Booking booking)
    {
        var responseDto = MapToBookingResponseDTO(booking);

        return new BookingDetailDTO
        {
            BookingId = responseDto.BookingId,
            FieldId = responseDto.FieldId,
            FieldName = responseDto.FieldName,
            FacilityName = responseDto.FacilityName,
            FacilityAddress = responseDto.FacilityAddress,
            UserId = responseDto.UserId,
            CustomerName = responseDto.CustomerName,
            Title = responseDto.Title,
            Date = responseDto.Date,
            StartTime = responseDto.StartTime,
            EndTime = responseDto.EndTime,
            Status = responseDto.Status,
            StatusPayment = responseDto.StatusPayment,
            CreateAt = responseDto.CreateAt,
            GuestName = responseDto.GuestName,
            GuestPhone = responseDto.GuestPhone,
            FieldPrice = responseDto.FieldPrice,
            Notes = responseDto.Notes,
            Field = booking.Field != null ? new FieldInfoDTO
            {
                FieldId = booking.Field.FieldId,
                FieldName = booking.Field.FieldName,
                Description = booking.Field.Description,
                Price = responseDto.FieldPrice,
                CategoryName = booking.Field.Category?.CategoryFieldName,
                Facility = booking.Field.Fac != null ? new FacilityInfoDTO
                {
                    FacId = booking.Field.Fac.FacId,
                    Address = booking.Field.Fac.Address,
                    OpenTime = booking.Field.Fac.OpenTime,
                    CloseTime = booking.Field.Fac.CloseTime,
                    Description = booking.Field.Fac.Description
                } : null
            } : null,
            Customer = booking.UIdNavigation?.Customer != null ? new CustomerInfoDTO
            {
                UserId = booking.UId ?? 0,
                Name = booking.UIdNavigation.Customer?.Name,
                Phone = booking.UIdNavigation.Customer?.Phone,
                Email = booking.UIdNavigation?.UEmail
            } : null,
            Order = booking.Orders?.FirstOrDefault() != null ? new OrderInfoDTO
            {
                OrderId = booking.Orders.First().OrderId,
                TotalAmount = booking.Orders.First().TotalPrice,
                StatusPayment = booking.Orders.First().StatusPayment,
                ContentPayment = booking.Orders.First().ContentPayment,
                CreateAt = booking.Orders.First().CreateAt,
                Services = booking.Orders.First().OrderServices?.Select(os => new BookingServiceDTO
                {
                    ServiceId = os.Service?.ServiceId ?? 0,
                    ServiceName = os.Service?.ServiceName,
                    Price = os.Service?.Price,
                    Quantity = os.Quantity,
                    TotalPrice = (os.Service?.Price ?? 0) * (os.Quantity ?? 1)
                }).ToList(),
                Discount = booking.Orders.First().Discount != null ? new DiscountInfoDTO
                {
                    DiscountId = booking.Orders.First().Discount.DiscountId,
                    DiscountPercentage = booking.Orders.First().Discount.DiscountPercentage,
                    Description = booking.Orders.First().Discount.Description
                } : null
            } : null,
            BookedSlots = booking.FieldBookingSchedules?
                .Select(slot => new BookingSlotDetailDTO
                {
                    ScheduleId = slot.ScheduleId,
                    FieldId = slot.FieldId ?? 0,
                    FieldName = slot.Field?.FieldName,
                    Date = slot.Date ?? DateOnly.MinValue,
                    StartTime = slot.StartTime ?? TimeOnly.MinValue,
                    EndTime = slot.EndTime ?? TimeOnly.MinValue,
                    Price = slot.Price,
                    Status = slot.Status ?? "Booked",
                    Notes = slot.Notes
                })
                .OrderBy(s => s.Date)
                .ThenBy(s => s.StartTime)
                .ToList()
        };
    }
}

