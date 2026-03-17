using SportZone.Shared.DTOs;
using SportZone_API.Models;

namespace SportZone_API.Services.Interfaces
{
    public interface IServiceService
    {
        // L?y t?t c? Services
        Task<IEnumerable<ServiceDTO>> GetAllServicesAsync();

        // L?y Service theo ID v?i thông tin chi ti?t
        Task<ServiceResponseDTO?> GetServiceByIdAsync(int serviceId);

        // L?y Services theo Facility ID
        Task<IEnumerable<ServiceDTO>> GetServicesByFacilityIdAsync(int facilityId);

        // L?y Services theo tr?ng thái
        Task<IEnumerable<ServiceDTO>> GetServicesByStatusAsync(string status);

        // T?o Service m?i
        Task<ServiceResponseDTO> CreateServiceAsync(CreateServiceDTO createServiceDto);

        // C?p nh?t Service
        Task<ServiceResponseDTO?> UpdateServiceAsync(int serviceId, UpdateServiceDTO updateServiceDto);

        // Xóa Service
        Task<bool> DeleteServiceAsync(int serviceId);

        // Ki?m tra Service có t?n t?i theo ID
        Task<bool> ServiceExistsByIdAsync(int serviceId);

        // L?y Services v?i phân trang
        Task<(IEnumerable<ServiceDTO> Services, int TotalCount)> GetServicesWithPaginationAsync(int pageNumber, int pageSize);
    }
}
