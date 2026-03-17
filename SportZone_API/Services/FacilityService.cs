using AutoMapper;
using Microsoft.AspNetCore.Hosting;
using SportZone.Shared.DTOs;
using SportZone_API.Helpers;
using SportZone_API.Models;
using SportZone_API.Repositories.Interfaces;
using SportZone_API.Services.Interfaces;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System;
using Microsoft.AspNetCore.SignalR; // Thêm using này
using SportZone_API.Hubs; // Thêm using này

namespace SportZone_API.Services
{
    public class FacilityService : IFacilityService
    {
        private readonly IFacilityRepository _repository;
        private readonly IMapper _mapper;
        private readonly IWebHostEnvironment _env;
        private readonly IHubContext<NotificationHub> _hubContext; // Khai báo HubContext

        public FacilityService(
            IFacilityRepository repository,
            IMapper mapper,
            IWebHostEnvironment env,
            IHubContext<NotificationHub> hubContext) // Thêm vào constructor
        {
            _repository = repository;
            _mapper = mapper;
            _env = env;
            _hubContext = hubContext;
        }

        public async Task<ServiceResponse<List<FacilityDto>>> GetAllFacilities(string? searchText = null)
        {
            try
            {
                var facilities = await _repository.GetAllAsync(searchText);
                var facilityDtos = _mapper.Map<List<FacilityDto>>(facilities);

                if (facilityDtos == null || !facilityDtos.Any())
                {
                    return new ServiceResponse<List<FacilityDto>>
                    {
                        Success = true,
                        Message = "Không tìm th?y co s? nào.",
                        Data = new List<FacilityDto>()
                    };
                }

                return new ServiceResponse<List<FacilityDto>>
                {
                    Success = true,
                    Message = "L?y danh sách co s? thành công.",
                    Data = facilityDtos
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<List<FacilityDto>>
                {
                    Success = false,
                    Message = $"Ðã x?y ra l?i khi l?y danh sách co s?: {ex.Message}",
                    Data = null
                };
            }
        }

        public async Task<ServiceResponse<List<FacilityDetailDto>>> GetAllFacilitiesWithDetails(string? searchText = null)
        {
            try
            {
                var facilities = await _repository.GetAllWithDetailsAsync(searchText);
                var facilityDetailDtos = _mapper.Map<List<FacilityDetailDto>>(facilities);

                if (facilityDetailDtos == null || !facilityDetailDtos.Any())
                {
                    return new ServiceResponse<List<FacilityDetailDto>>
                    {
                        Success = true,
                        Message = "Không tìm th?y co s? nào.",
                        Data = new List<FacilityDetailDto>()
                    };
                }

                return new ServiceResponse<List<FacilityDetailDto>>
                {
                    Success = true,
                    Message = "L?y danh sách co s? chi ti?t thành công.",
                    Data = facilityDetailDtos
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<List<FacilityDetailDto>>
                {
                    Success = false,
                    Message = $"Ðã x?y ra l?i khi l?y danh sách co s? chi ti?t: {ex.Message}",
                    Data = null
                };
            }
        }

        public async Task<ServiceResponse<List<FacilityDetailDto>>> GetFacilitiesByFilter(string? categoryFieldName = null, string? address = null)
        {
            try
            {
                var facilities = await _repository.GetFacilitiesByFilterAsync(categoryFieldName, address);
                var facilityDetailDtos = _mapper.Map<List<FacilityDetailDto>>(facilities);

                if (facilityDetailDtos == null || !facilityDetailDtos.Any())
                {
                    return new ServiceResponse<List<FacilityDetailDto>>
                    {
                        Success = true,
                        Message = "Không tìm th?y co s? nào phù h?p v?i b? l?c.",
                        Data = new List<FacilityDetailDto>()
                    };
                }

                return new ServiceResponse<List<FacilityDetailDto>>
                {
                    Success = true,
                    Message = "L?y danh sách co s? theo b? l?c thành công.",
                    Data = facilityDetailDtos
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<List<FacilityDetailDto>>
                {
                    Success = false,
                    Message = $"Ðã x?y ra l?i khi l?y danh sách co s? theo b? l?c: {ex.Message}",
                    Data = null
                };
            }
        }

        public async Task<FacilityDto?> GetFacilityById(int id)
        {
            var facility = await _repository.GetByIdAsync(id);
            return _mapper.Map<FacilityDto>(facility);
        }

        public async Task<ServiceResponse<FacilityDto>> CreateFacility(FacilityDto dto)
        {
            var imageUrls = new List<string>();
            var uploadedFilesPaths = new List<string>();
            const string subFolderName = "FacilityImages";

            if (dto.Images != null && dto.Images.Any())
            {
                foreach (var imageFile in dto.Images)
                {
                    var (isValid, errorMessage) = ImageUpload.ValidateImage(imageFile);
                    if (!isValid)
                    {
                        return new ServiceResponse<FacilityDto> { Success = false, Message = errorMessage };
                    }
                    var imageUrl = await ImageUpload.SaveImageAsync(imageFile, _env.WebRootPath, subFolderName);
                    if (imageUrl == null)
                    {
                        foreach (var path in uploadedFilesPaths)
                        {
                            System.IO.File.Delete(Path.Combine(_env.WebRootPath, path.TrimStart('/')));
                        }
                        return new ServiceResponse<FacilityDto> { Success = false, Message = "L?i khi luu file ?nh." };
                    }
                    imageUrls.Add(imageUrl);
                    uploadedFilesPaths.Add(imageUrl);
                }
            }

            try
            {
                var facility = _mapper.Map<Facility>(dto);
                facility.Images = imageUrls.Select(url => new Image { ImageUrl = url }).ToList();

                await _repository.AddAsync(facility);
                await _repository.SaveChangesAsync();

                var createdFacility = await _repository.GetByIdAsync(facility.FacId);

                // G?i thông báo t?i Admin khi có co s? m?i du?c t?o
                await _hubContext.Clients.Group("Admin").SendAsync("ReceiveNotification", $"Co s? m?i '{facility.Name}' dã du?c t?o.");

                return new ServiceResponse<FacilityDto>
                {
                    Success = true,
                    Message = "T?o co s? thành công.",
                    Data = _mapper.Map<FacilityDto>(createdFacility)
                };
            }
            catch (Exception ex)
            {
                foreach (var url in uploadedFilesPaths)
                {
                    ImageUpload.DeleteImage(url, _env.WebRootPath);
                }

                return new ServiceResponse<FacilityDto>
                {
                    Success = false,
                    Message = $"Ðã x?y ra l?i khi t?o co s?: {ex.Message}",
                    Data = null
                };
            }
        }

        public async Task<ServiceResponse<FacilityDto>> UpdateFacility(int id, FacilityUpdateDto dto)
        {
            try
            {
                var facility = await _repository.GetByIdAsync(id);
                if (facility == null)
                    return new ServiceResponse<FacilityDto> { Success = false, Message = "Không tìm th?y co s?." };

                var oldName = facility.Name; // Luu tên cu d? dùng cho thông báo

                var imageUrls = new List<string>();
                if (dto.ExistingImageUrls != null)
                {
                    imageUrls.AddRange(dto.ExistingImageUrls);
                }

                if (dto.NewImages != null && dto.NewImages.Any())
                {
                    foreach (var imageFile in dto.NewImages)
                    {
                        var (isValid, errorMessage) = ImageUpload.ValidateImage(imageFile);
                        if (!isValid)
                        {
                            return new ServiceResponse<FacilityDto> { Success = false, Message = errorMessage };
                        }
                        var newImageUrl = await ImageUpload.SaveImageAsync(imageFile, _env.WebRootPath, "FacilityImages");
                        if (newImageUrl == null)
                        {
                            return new ServiceResponse<FacilityDto> { Success = false, Message = "L?i khi luu file ?nh m?i." };
                        }
                        imageUrls.Add(newImageUrl);
                    }
                }

                var imagesToDelete = facility.Images.Where(img => !imageUrls.Contains(img.ImageUrl)).ToList();
                foreach (var img in imagesToDelete)
                {
                    ImageUpload.DeleteImage(img.ImageUrl, _env.WebRootPath);
                }

                _mapper.Map(dto, facility);

                var currentImageUrls = facility.Images.Select(img => img.ImageUrl).ToList();
                
                if (!currentImageUrls.SequenceEqual(imageUrls))
                {
                    // Remove all current images manually from database to avoid tracking conflicts
                    var existingImages = await _repository.GetImagesByFacilityIdAsync(facility.FacId);
                    await _repository.RemoveImagesAsync(existingImages);
                    await _repository.SaveChangesAsync();
                    
                    // Clear the collection
                    facility.Images.Clear();
                    
                    // Add new images
                    var newImages = imageUrls.Select(url => new Image { ImageUrl = url, FacId = facility.FacId }).ToList();
                    await _repository.AddImagesAsync(newImages);
                    
                    // Update facility without images first
                    await _repository.UpdateAsync(facility);
                    await _repository.SaveChangesAsync();
                }
                else
                {
                    await _repository.UpdateAsync(facility);
                    await _repository.SaveChangesAsync();
                }

                var updatedFacility = await _repository.GetByIdAsync(id);

                // G?i thông báo t?i Admin khi có co s? du?c c?p nh?t
                if (oldName != updatedFacility?.Name)
                {
                    await _hubContext.Clients.Group("Admin").SendAsync("ReceiveNotification", $"Co s? '{oldName}' dã du?c c?p nh?t thành '{updatedFacility.Name}'.");
                }
                else
                {
                    await _hubContext.Clients.Group("Admin").SendAsync("ReceiveNotification", $"Thông tin co s? '{updatedFacility?.Name}' dã du?c c?p nh?t.");
                }

                return new ServiceResponse<FacilityDto>
                {
                    Success = true,
                    Message = "C?p nh?t co s? thành công.",
                    Data = _mapper.Map<FacilityDto>(updatedFacility)
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<FacilityDto>
                {
                    Success = false,
                    Message = $"Ðã x?y ra l?i khi c?p nh?t co s?: {ex.Message}",
                    Data = null
                };
            }
        }

        public async Task<ServiceResponse<object>> DeleteFacility(int id)
        {
            try
            {
                var facility = await _repository.GetByIdAsync(id);
                if (facility == null)
                    return new ServiceResponse<object> { Success = false, Message = "Không tìm th?y co s?." };

                // L?y tên co s? tru?c khi xóa
                var facilityName = facility.Name;

                await _repository.DeleteAsync(facility);
                await _repository.SaveChangesAsync();

                // G?i thông báo t?i Admin khi có co s? b? xóa
                await _hubContext.Clients.Group("Admin").SendAsync("ReceiveNotification", $"Co s? '{facilityName}' (ID: {id}) dã b? xóa.");

                return new ServiceResponse<object>
                {
                    Success = true,
                    Message = "Xóa co s? thành công."
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<object>
                {
                    Success = false,
                    Message = $"Ðã x?y ra l?i khi xóa co s?: {ex.Message}"
                };
            }
        }

        public async Task<ServiceResponse<List<FacilityDto>>> GetFacilitiesByUserId(int userId)
        {
            try
            {
                var facilities = await _repository.GetByUserIdAsync(userId);
                var facilityDtos = _mapper.Map<List<FacilityDto>>(facilities);
                if (facilityDtos == null || !facilityDtos.Any())
                {
                    return new ServiceResponse<List<FacilityDto>>
                    {
                        Success = true,
                        Message = $"Không tìm th?y co s? nào cho ngu?i dùng có ID {userId}.",
                        Data = new List<FacilityDto>()
                    };
                }

                return new ServiceResponse<List<FacilityDto>>
                {
                    Success = true,
                    Message = $"L?y danh sách co s? cho ngu?i dùng có ID {userId} thành công.",
                    Data = facilityDtos
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<List<FacilityDto>>
                {
                    Success = false,
                    Message = $"Ðã x?y ra l?i khi l?y danh sách co s? cho ngu?i dùng có ID {userId}: {ex.Message}",
                    Data = null
                };
            }
        }

        public async Task<ServiceResponse<IEnumerable<string>>> GetCategoryFieldNamesByFacilityId(int facilityId)
        {
            var response = new ServiceResponse<IEnumerable<string>>();
            try
            {
                var categoryFields = await _repository.GetCategoryFieldsByFacilityIdAsync(facilityId);

                if (categoryFields == null || !categoryFields.Any())
                {
                    response.Success = false;
                    response.Message = $"Không tìm th?y lo?i sân nào cho co s? v?i ID {facilityId}.";
                    return response;
                }

                response.Data = categoryFields.Select(cf => cf.CategoryFieldName).ToList()!;
                response.Success = true;
                response.Message = $"Ðã l?y t?t c? tên lo?i sân cho co s? v?i ID {facilityId}.";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = "Ðã x?y ra l?i không mong mu?n khi l?y tên lo?i sân theo co s?.";
            }
            return response;
        }
    }
}
