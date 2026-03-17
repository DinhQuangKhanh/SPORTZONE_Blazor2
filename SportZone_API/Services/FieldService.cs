using SportZone.Shared.DTOs;
using SportZone_API.Models;
using SportZone_API.Services.Interfaces;
using AutoMapper;
using SportZone_API.Repositories.Interfaces;
using Microsoft.AspNetCore.SignalR;
using SportZone_API.Hubs;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;
using SportZone_API.Repositories;

namespace SportZone_API.Services
{
    public class FieldService : IFieldService
    {
        private readonly IFieldRepository _fieldRepository;
        private readonly IFacilityRepository _facilityRepository; 
        private readonly IMapper _mapper;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public FieldService(
            IFieldRepository fieldRepository,
            IFacilityRepository facilityRepository, 
            IMapper mapper,
            IHubContext<NotificationHub> hubContext,
            IHttpContextAccessor httpContextAccessor)
        {
            _fieldRepository = fieldRepository;
            _facilityRepository = facilityRepository; 
            _mapper = mapper;
            _hubContext = hubContext;
            _httpContextAccessor = httpContextAccessor;
        }

        // --- Các phuong th?c Read không thay d?i ---

        public async Task<IEnumerable<FieldResponseDTO>> GetAllFieldsAsync()
        {
            try
            {
                return await _fieldRepository.GetAllFieldsAsync();
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi l?y danh sách sân: {ex.Message}", ex);
            }
        }

        public async Task<IEnumerable<FieldResponseDTO>> GetAllFieldsAsync(string? searchTerm)
        {
            try
            {
                return await _fieldRepository.GetAllFieldsAsync(searchTerm);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi tìm ki?m sân: {ex.Message}", ex);
            }
        }

        public async Task<FieldResponseDTO> GetFieldByIdAsync(int fieldId)
        {
            try
            {
                if (fieldId <= 0)
                    throw new ArgumentException("ID sân ph?i l?n hon 0", nameof(fieldId));

                return await _fieldRepository.GetFieldByIdAsync(fieldId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi l?y sân v?i ID {fieldId}: {ex.Message}", ex);
            }
        }

        public async Task<Field?> GetFieldEntityByIdAsync(int fieldId)
        {
            try
            {
                if (fieldId <= 0)
                    throw new ArgumentException("ID sân ph?i l?n hon 0", nameof(fieldId));
                return await _fieldRepository.GetFieldEntityByIdAsync(fieldId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi l?y th?c th? sân v?i ID {fieldId}: {ex.Message}", ex);
            }
        }

        public async Task<IEnumerable<FieldResponseDTO>> GetFieldsByFacilityAsync(int facId)
        {
            try
            {
                if (facId <= 0)
                    throw new ArgumentException("ID co s? không h?p l?");

                return await _fieldRepository.GetFieldsByFacilityAsync(facId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi l?y danh sách sân theo co s?: {ex.Message}", ex);
            }
        }

        public async Task<IEnumerable<FieldResponseDTO>> GetFieldsByCategoryAsync(int categoryId)
        {
            try
            {
                if (categoryId <= 0)
                    throw new ArgumentException("ID lo?i sân không h?p l?");
                return await _fieldRepository.GetFieldsByCategoryAsync(categoryId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi l?y danh sách sân theo lo?i: {ex.Message}", ex);
            }
        }

        public async Task<IEnumerable<FieldResponseDTO>> GetFieldsByUserIdAsync(int userId)
        {
            try
            {
                if (userId <= 0)
                    throw new ArgumentException("ID ngu?i dùng không h?p l?");

                return await _fieldRepository.GetFieldsByUserIdAsync(userId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi l?y danh sách sân theo user: {ex.Message}", ex);
            }
        }

        public async Task<IEnumerable<FieldScheduleDTO>> GetFieldScheduleByFieldIdAsync(int fieldId)
        {
            try
            {
                if (fieldId <= 0)
                    throw new ArgumentException("ID sân không h?p l?");

                if (!await _fieldRepository.FieldExistsAsync(fieldId))
                    throw new ArgumentException("Sân không t?n t?i");

                return await _fieldRepository.GetFieldScheduleByFieldIdAsync(fieldId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi l?y l?ch sân: {ex.Message}", ex);
            }
        }

        // --- Các phuong th?c Create, Update, Delete có áp d?ng SignalR ---

        public async Task<Field> CreateFieldAsync(FieldCreateDTO fieldDto)
        {
            try
            {
                if (fieldDto == null)
                    throw new ArgumentNullException(nameof(fieldDto), "D? li?u sân không du?c d? tr?ng");

                if (string.IsNullOrWhiteSpace(fieldDto.FieldName))
                    throw new ArgumentException("Tên sân là b?t bu?c");

                if (await _fieldRepository.FieldNameExistsInFacilityAsync(fieldDto.FieldName, fieldDto.FacId))
                    throw new ArgumentException($"Tên sân '{fieldDto.FieldName}' dã t?n t?i trong co s? này");

                var newField = await _fieldRepository.CreateFieldAsync(fieldDto);

                if (newField.FacId.HasValue)
                {
                    // S?a dòng này d? g?i dúng Repository
                    var facility = await _facilityRepository.GetByIdAsync(newField.FacId.Value);

                    var message = new
                    {
                        Action = "Create",
                        Message = $"Sân m?i '{newField.FieldName}' dã du?c t?o thành công t?i co s? '{facility?.Name}'.",
                        Field = _mapper.Map<FieldResponseDTO>(newField)
                    };

                    await _hubContext.Clients.All.SendAsync("ReceiveFieldUpdate", message);
                }

                return newField;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi t?o sân: {ex.Message}", ex);
            }
        }

        public async Task<bool> UpdateFieldAsync(int fieldId, FieldUpdateDTO fieldDto)
        {
            try
            {
                if (fieldId <= 0)
                    throw new ArgumentException("ID sân không h?p l?");
                if (fieldDto == null)
                    throw new ArgumentNullException(nameof(fieldDto), "D? li?u c?p nh?t không du?c d? tr?ng");
                if (!await _fieldRepository.FieldExistsAsync(fieldId))
                    throw new ArgumentException("Sân không t?n t?i");

                var currentField = await _fieldRepository.GetFieldByIdAsync(fieldId);
                if (currentField != null && currentField.FacId.HasValue)
                {
                    if (!string.IsNullOrWhiteSpace(fieldDto.FieldName) && fieldDto.FieldName != currentField.FieldName)
                    {
                        var existingFields = await _fieldRepository.GetFieldsByFacilityAsync(currentField.FacId.Value);
                        if (existingFields.Any(f => f.FieldId != fieldId && f.FieldName == fieldDto.FieldName))
                        {
                            throw new ArgumentException($"Tên sân '{fieldDto.FieldName}' dã t?n t?i trong co s? này");
                        }
                    }

                    var isSuccess = await _fieldRepository.UpdateFieldAsync(fieldId, fieldDto);
                    if (isSuccess)
                    {
                        var updatedField = await _fieldRepository.GetFieldByIdAsync(fieldId);

                        var message = new
                        {
                            Action = "Update",
                            Message = $"Thông tin sân '{currentField.FieldName}' dã du?c c?p nh?t thành công.",
                            Field = _mapper.Map<FieldResponseDTO>(updatedField)
                        };

                        await _hubContext.Clients.Group($"facility-{currentField.FacId.Value}").SendAsync("ReceiveFieldUpdate", message);
                    }
                    return isSuccess;
                }

                return false;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi c?p nh?t sân v?i ID {fieldId}: {ex.Message}", ex);
            }
        }

        public async Task<bool> DeleteFieldAsync(int fieldId)
        {
            try
            {
                if (fieldId <= 0)
                    throw new ArgumentException("ID sân không h?p l?", nameof(fieldId));

                var fieldToDelete = await _fieldRepository.GetFieldByIdAsync(fieldId);
                if (fieldToDelete == null)
                    throw new Exception("Sân không t?n t?i");

                bool isDeleted = await _fieldRepository.DeleteFieldAsync(fieldId);
                if (isDeleted)
                {
                    if (fieldToDelete.FacId.HasValue)
                    {
                        var message = new
                        {
                            Action = "Delete",
                            Message = $"Sân '{fieldToDelete.FieldName}' dã b? xóa kh?i h? th?ng.",
                            FieldId = fieldId
                        };
                        await _hubContext.Clients.Group($"facility-{fieldToDelete.FacId.Value}").SendAsync("ReceiveFieldUpdate", message);
                    }
                }
                return isDeleted;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i service khi xóa sân v?i ID {fieldId}: {ex.Message}", ex);
            }
        }
    }
}
