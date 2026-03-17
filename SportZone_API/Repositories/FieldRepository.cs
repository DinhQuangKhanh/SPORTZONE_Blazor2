using Microsoft.EntityFrameworkCore;
using SportZone_API.Models;
using SportZone.Shared.DTOs;
using AutoMapper;
using SportZone_API.Repositories.Interfaces;

namespace SportZone_API.Repositories
{
    public class FieldRepository : IFieldRepository
    {
        private readonly SportZoneContext _context;
        private readonly IMapper _mapper;
        public FieldRepository(SportZoneContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }
        public async Task<IEnumerable<FieldResponseDTO>> GetAllFieldsAsync()
        {
            var fields = await _context.Fields
                .Include(f => f.Fac)
                .Include(f => f.Category)
                .ToListAsync();
            return _mapper.Map<IEnumerable<FieldResponseDTO>>(fields);
        }

        public async Task<IEnumerable<FieldResponseDTO>> GetAllFieldsAsync(string? searchTerm)
        {
            try
            {
                var query =_context.Fields
                    .Include(f => f.Fac)
                    .Include(f => f.Category)
                    .AsQueryable();
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    searchTerm = searchTerm.Trim().ToLower();
                    query = query.Where(f =>
                        f.FieldName!.ToLower().Contains(searchTerm) ||
                        f.Description!.ToLower().Contains(searchTerm) ||
                        f.Fac!.Name!.ToLower().Contains(searchTerm) ||
                        f.Fac!.Address!.ToLower().Contains(searchTerm) ||
                        f.Category!.CategoryFieldName!.ToLower().Contains(searchTerm));
                }

                var fields = await query.ToListAsync();
                return _mapper.Map<IEnumerable<FieldResponseDTO>>(fields);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y danh sách sân: {ex.Message}", ex);
            }
        }

        public async Task<FieldResponseDTO?> GetFieldByIdAsync(int fieldId)
        {
            try
            {
                var field = await _context.Fields
                    .Include(f => f.Fac)
                    .Include(f => f.Category)
                    .FirstOrDefaultAsync(f => f.FieldId == fieldId);
                return field != null ? _mapper.Map<FieldResponseDTO>(field) : null;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y sân v?i ID {fieldId}: {ex.Message}", ex);
            }
        }

        public async Task<Field?> GetFieldEntityByIdAsync(int fieldId)
        {
            try
            {
                var field = await _context.Fields
                    .Include(f => f.Fac)
                    .Include(f => f.Category)
                    .FirstOrDefaultAsync(f => f.FieldId == fieldId);
                return field;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y sân v?i ID {fieldId}: {ex.Message}", ex);
            }
        }

        public async Task<IEnumerable<FieldResponseDTO>> GetFieldsByFacilityAsync(int facId)
        {
            try
            {
                var fields = await _context.Fields
                    .Include(f => f.Fac)
                    .Include(f => f.Category)
                    .Where(f => f.FacId == facId)
                    .ToListAsync();
                return _mapper.Map<IEnumerable<FieldResponseDTO>>(fields);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y danh sách sân theo co s? v?i ID {facId}: {ex.Message}", ex);
            }
        }

        public async Task<IEnumerable<FieldResponseDTO>> GetFieldsByCategoryAsync(int categoryId)
        {
            try
            {
                var fields = await _context.Fields
                    .Include(f => f.Fac)
                    .Include(f => f.Category)
                    .Where(f => f.CategoryId == categoryId)
                    .ToListAsync();
                return _mapper.Map<IEnumerable<FieldResponseDTO>>(fields);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y danh sách sân theo lo?i v?i ID {categoryId}: {ex.Message}", ex);
            }
        }

        public async Task<IEnumerable<FieldResponseDTO>> GetFieldsByUserIdAsync(int userId)
        {
            try
            {
                var fields = await _context.Fields
                    .Include(f => f.Fac)
                        .ThenInclude(fac => fac.UIdNavigation)
                    .Include(f => f.Category)
                    .Where(f => f.Fac!.UId == userId)
                    .ToListAsync();

                return _mapper.Map<IEnumerable<FieldResponseDTO>>(fields);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y danh sách sân theo ngu?i dùng v?i ID {userId}: {ex.Message}", ex);
            }
        }

        public async Task<IEnumerable<FieldScheduleDTO>> GetFieldScheduleByFieldIdAsync(int fieldId)
        {
            try
            {
                var schedule = await _context.FieldBookingSchedules
                    .Include(fbs => fbs.Field)
                    .Include(fbs => fbs.Booking)
                    .Where(fbs => fbs.FieldId == fieldId)
                    .OrderBy(fbs => fbs.Date)
                    .ThenBy(fbs => fbs.StartTime)
                    .ToListAsync();

                var scheduleDto = schedule.Select(s => new FieldScheduleDTO
                {
                    ScheduleId = s.ScheduleId,
                    FieldId = s.FieldId,
                    FieldName = s.Field?.FieldName,
                    BookingId = s.BookingId,
                    BookingTitle = s.Booking?.Title,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    Date = s.Date,
                    Notes = s.Notes,
                    Status = s.Status,
                    Price = s.Price
                });

                return scheduleDto;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y l?ch sân v?i ID {fieldId}: {ex.Message}", ex);
            }
        }

        public async Task<Field> CreateFieldAsync(FieldCreateDTO fieldDto)
        {
            try
            {
                if (!await FacilityExistsAsync(fieldDto.FacId))
                {
                    throw new ArgumentException($"Co s? v?i ID {fieldDto.FacId} không t?n t?i.");
                }
                if (!await CategoryExistAsync(fieldDto.CategoryId))
                {
                    throw new ArgumentException($"Lo?i sân v?i ID {fieldDto.CategoryId} không t?n t?i.");
                }
                var field = _mapper.Map<Field>(fieldDto);
                //field.IsBookingEnable = true;
                _context.Fields.Add(field);
                await _context.SaveChangesAsync();
                return field;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi t?o sân: {ex.Message}", ex);
            }
        }

        public async Task<bool> UpdateFieldAsync(int fieldId, FieldUpdateDTO fieldDto)
        {
            try
            {
                var field = await _context.Fields.FindAsync(fieldId);
                if (field == null)
                {
                    return false;
                }
                if (fieldDto.CategoryId.HasValue && !await CategoryExistAsync(fieldDto.CategoryId.Value))
                {
                    throw new ArgumentException($"Lo?i sân v?i ID {fieldDto.CategoryId.Value} không t?n t?i.");
                }
                _mapper.Map(fieldDto, field);
                _context.Fields.Update(field);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi c?p nh?t sân v?i ID {fieldId}: {ex.Message}", ex);
            }
        }

        public async Task<bool> DeleteFieldAsync(int fieldId)
        {
            try
            {
                var field = await _context.Fields.FindAsync(fieldId);
                if (field == null)
                {
                    return false;
                }
                _context.Fields.Remove(field);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi xóa sân v?i ID {fieldId}: {ex.Message}", ex);
            }
        }
        public async Task<bool> FieldExistsAsync(int fieldId)
        {
            return await _context.Fields.AnyAsync(f => f.FieldId == fieldId);
        }

        public async Task<bool> FacilityExistsAsync(int facId)
        {
            return await _context.Facilities.AnyAsync(f => f.FacId == facId);
        }

        public async Task<bool> CategoryExistAsync(int categoryId)
        {
            return await _context.CategoryFields.AnyAsync(c => c.CategoryFieldId == categoryId);
        }

        public async Task<bool> FieldNameExistsInFacilityAsync(string fieldName, int facId)
        {
            return await _context.Fields.AnyAsync(f => f.FieldName.ToLower() == fieldName && f.FacId == facId);
        }

        public Task<bool> CategoryExistsAsync(int categoryId)
        {
            throw new NotImplementedException();
        }
    }
}
