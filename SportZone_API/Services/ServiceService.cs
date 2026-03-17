using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using SportZone.Shared.DTOs;
using SportZone_API.Helpers;
using SportZone_API.Hubs;
using SportZone_API.Models;
using SportZone_API.Repositories.Interfaces;
using SportZone_API.Repository.Interfaces;
using SportZone_API.Services.Interfaces;
using System.Runtime.InteropServices;

namespace SportZone_API.Services
{
    public class ServiceService : IServiceService
    {
        private readonly IServiceRepository _serviceRepository;
        private readonly IMapper _mapper;
        private readonly IWebHostEnvironment _env;
        private readonly IHubContext<NotificationHub> _hubContext;

        public ServiceService(IServiceRepository serviceRepository, IMapper mapper, IWebHostEnvironment env, IHubContext<NotificationHub> hubContext)
        {
            _serviceRepository = serviceRepository;
            _mapper = mapper;
            _env = env;
            _hubContext = hubContext;
        }

        public async Task<IEnumerable<ServiceDTO>> GetAllServicesAsync()
        {
            var services = await _serviceRepository.GetAllServicesAsync();
            return _mapper.Map<IEnumerable<ServiceDTO>>(services);
        }

        public async Task<ServiceResponseDTO?> GetServiceByIdAsync(int serviceId)
        {
            var service = await _serviceRepository.GetServiceByIdAsync(serviceId);
            if (service == null)
            {
                return null;
            }
            return _mapper.Map<ServiceResponseDTO>(service);
        }

        public async Task<IEnumerable<ServiceDTO>> GetServicesByFacilityIdAsync(int facilityId)
        {
            var services = await _serviceRepository.GetServicesByFacilityIdAsync(facilityId);
            return _mapper.Map<IEnumerable<ServiceDTO>>(services);
        }

        public async Task<IEnumerable<ServiceDTO>> GetServicesByStatusAsync(string status)
        {
            if (!IsValidStatus(status))
                throw new ArgumentException("Status ph?i là 'Active' ho?c 'Inactive'");

            var services = await _serviceRepository.GetServicesByStatusAsync(status);
            return _mapper.Map<IEnumerable<ServiceDTO>>(services);
        }

        private static bool IsValidStatus(string? status)
        {
            return status == "Active" || status == "Inactive";
        }

        public async Task<ServiceResponseDTO> CreateServiceAsync(CreateServiceDTO createServiceDto)
        {
            if (!await _serviceRepository.FacilityExistsAsync(createServiceDto.FacId))
                throw new ArgumentException("Facility không t?n t?i");

            ValidateServiceData(createServiceDto.ServiceName, createServiceDto.Price, createServiceDto.Status);

            var service = _mapper.Map<Service>(createServiceDto);

            if (createServiceDto.ImageFile != null)
            {
                const string subFolderName = "ServiceImages";
                var (isValid, errorMessage) = ImageUpload.ValidateImage(createServiceDto.ImageFile);
                if (!isValid)
                {
                    throw new ArgumentException(errorMessage);
                }
                var imageUrl = await ImageUpload.SaveImageAsync(createServiceDto.ImageFile, _env.WebRootPath, subFolderName);
                if (imageUrl == null)
                {
                    throw new InvalidOperationException("L?i khi luu file ?nh.");
                }
                service.Image = imageUrl;
            }

            try
            {
                var createdService = await _serviceRepository.CreateServiceAsync(service);
                var createdServiceDTO = _mapper.Map<ServiceResponseDTO>(createdService);

                // G?i thông báo d?n ngu?i qu?n lý co s? và c?p nh?t UI real-time
                var message = $"D?ch v? m?i '{createdService.ServiceName}' v?i giá {createdService.Price:N0} VNÐ dã du?c thêm vào co s? c?a b?n. Tr?ng thái: {createdService.Status}.";
                await _hubContext.Clients.Group($"facility-{createdService.FacId}").SendAsync("ReceiveNotification", message);
                await _hubContext.Clients.Group($"facility-{createdService.FacId}").SendAsync("ServiceCreated", createdServiceDTO);

                return createdServiceDTO;
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(service.Image))
                {
                    ImageUpload.DeleteImage(service.Image, _env.WebRootPath);
                }
                throw new InvalidOperationException($"L?i khi t?o d?ch v?: {ex.Message}", ex);
            }
        }

        public async Task<ServiceResponseDTO?> UpdateServiceAsync(int serviceId, UpdateServiceDTO updateServiceDTO)
        {
            var existingService = await _serviceRepository.GetServiceByIdAsync(serviceId);
            if (existingService == null)
                return null;

            if (updateServiceDTO.FacId.HasValue && !await _serviceRepository.FacilityExistsAsync(updateServiceDTO.FacId.Value))
            {
                throw new ArgumentException("Facility không t?n t?i");
            }

            if (updateServiceDTO.ImageFile != null)
            {
                const string subFolderName = "ServiceImages";
                var (isValid, errorMessage) = ImageUpload.ValidateImage(updateServiceDTO.ImageFile);
                if (!isValid)
                {
                    throw new ArgumentException(errorMessage);
                }

                var newImageUrl = await ImageUpload.SaveImageAsync(updateServiceDTO.ImageFile, _env.WebRootPath, subFolderName);
                if (newImageUrl == null)
                {
                    throw new InvalidOperationException("L?i khi luu file ?nh m?i.");
                }

                if (!string.IsNullOrEmpty(existingService.Image))
                {
                    ImageUpload.DeleteImage(existingService.Image, _env.WebRootPath);
                }
                existingService.Image = newImageUrl;
            }
            else if (updateServiceDTO.RemoveImage && updateServiceDTO.ImageFile == null)
            {
                if (!string.IsNullOrEmpty(existingService.Image))
                {
                    ImageUpload.DeleteImage(existingService.Image, _env.WebRootPath);
                    existingService.Image = null; 
                }
            }

            ValidateServiceData(
                updateServiceDTO.ServiceName ?? existingService.ServiceName,
                updateServiceDTO.Price ?? existingService.Price ?? 0,
                updateServiceDTO.Status ?? existingService.Status
            );

            _mapper.Map(updateServiceDTO, existingService);

            try
            {
                var updatedService = await _serviceRepository.UpdateServiceAsync(existingService);
                var updatedServiceDTO = _mapper.Map<ServiceResponseDTO>(updatedService);
                var updatedFields = new List<string>();
                if (updateServiceDTO.ServiceName != null && updateServiceDTO.ServiceName != updatedService.ServiceName)
                {
                    updatedFields.Add($"Tên d?ch v? dã d?i thành '{updatedService.ServiceName}'");
                }
                if (updateServiceDTO.Price.HasValue && updateServiceDTO.Price.Value != existingService.Price)
                {
                    updatedFields.Add($"Giá dã d?i t? {existingService.Price:N0} VNÐ thành {updatedService.Price:N0} VNÐ");
                }
                if (updateServiceDTO.Status != null && updateServiceDTO.Status != existingService.Status)
                {
                    updatedFields.Add($"Tr?ng thái dã d?i t? '{existingService.Status}' thành '{updatedService.Status}'");
                }
                string message;
                if (updatedFields.Any())
                {
                    message = $"D?ch v? '{updatedService.ServiceName}' dã du?c c?p nh?t. C? th?: {string.Join(", ", updatedFields)}.";
                }
                else
                {
                    message = $"Thông tin c?a d?ch v? '{updatedService.ServiceName}' dã du?c c?p nh?t.";
                }
                await _hubContext.Clients.Group($"facility-{updatedService.FacId}").SendAsync("ReceiveNotification", message);
                await _hubContext.Clients.Group($"facility-{updatedService.FacId}").SendAsync("ServiceUpdated", updatedServiceDTO);
                return updatedServiceDTO;
            }
            catch (Exception ex)
            {
                if (updateServiceDTO.ImageFile != null)
                {
                    ImageUpload.DeleteImage(existingService.Image!, _env.WebRootPath);
                }
                throw new InvalidOperationException($"L?i khi c?p nh?t d?ch v?: {ex.Message}", ex);
            }
        }

        private static void ValidateServiceData(string? serviceName, decimal price, string? status)
        {
            if (string.IsNullOrWhiteSpace(serviceName))
                throw new ArgumentException("Tên d?ch v? không du?c d? tr?ng");

            if (price < 0)
                throw new ArgumentException("Giá d?ch v? ph?i l?n hon ho?c b?ng 0");

            if (!IsValidStatus(status))
                throw new ArgumentException("Status ph?i là 'Active' ho?c 'Inactive'");
        }

        public async Task<bool> DeleteServiceAsync(int serviceId)
        {
            var service = await _serviceRepository.GetServiceByIdAsync(serviceId);
            if (service == null)
            {
                return false;
            }
            if (service.OrderServices.Any())
            {
                throw new InvalidOperationException("Không th? xóa d?ch v? vì dã có don hàng liên quan");
            }

            var facId = service.FacId;
            var serviceName = service.ServiceName;

            if (!string.IsNullOrEmpty(service.Image))
            {
                ImageUpload.DeleteImage(service.Image, _env.WebRootPath);
            }

            var isDeleted = await _serviceRepository.DeleteServiceAsync(serviceId);

            if (isDeleted)
            {
                var message = $"D?ch v? '{serviceName}' (ID: {serviceId}) dã b? xóa kh?i h? th?ng.";
                await _hubContext.Clients.Group($"facility-{facId}").SendAsync("ReceiveNotification", message);
                await _hubContext.Clients.Group($"facility-{facId}").SendAsync("ServiceDeleted", serviceId);
            }

            return isDeleted;
        }

        public async Task<bool> ServiceExistsByIdAsync(int serviceId)
        {
            return await _serviceRepository.ServiceExistsByIdAsync(serviceId);
        }

        public async Task<int> GetTotalServicesCountAsync()
        {
            return await _serviceRepository.GetTotalServicesCountAsync();
        }

        public async Task<(IEnumerable<ServiceDTO> Services, int TotalCount)> GetServicesWithPaginationAsync(int pageNumber, int pageSize)
        {
            if (pageNumber <= 0 || pageSize <= 0)
                throw new ArgumentException("Page number và page size ph?i l?n hon 0");

            var services = await _serviceRepository.GetServicesWithPaginationAsync(pageNumber, pageSize);
            var totalCount = await _serviceRepository.GetTotalServicesCountAsync();

            var servicesDtos = _mapper.Map<IEnumerable<ServiceDTO>>(services);

            return (servicesDtos, totalCount);
        }
    }
}
