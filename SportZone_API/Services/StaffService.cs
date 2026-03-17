using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using SportZone.Shared.DTOs;
using SportZone_API.Helpers;
using SportZone_API.Hubs;
using SportZone_API.Models;
using SportZone_API.Repositories.Interfaces;
using SportZone_API.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SportZone_API.Services
{
    public class StaffService : IStaffService
    {
        private readonly IStaffRepository _staffRepository;
        private readonly IFacilityRepository _facilityRepository;
        private readonly IMapper _mapper;
        private readonly IWebHostEnvironment _env;
        private readonly IHubContext<NotificationHub> _hubContext;

        public StaffService(
            IStaffRepository staffRepository,
            IFacilityRepository facilityRepository,
            IMapper mapper,
            IWebHostEnvironment env,
            IHubContext<NotificationHub> hubContext)
        {
            _staffRepository = staffRepository;
            _facilityRepository = facilityRepository;
            _mapper = mapper;
            _env = env;
            _hubContext = hubContext;
        }

        public async Task<ServiceResponse<IEnumerable<StaffDto>>> GetAllStaffAsync()
        {
            var staffList = await _staffRepository.GetAllStaffAsync();
            if (staffList == null || !staffList.Any())
            {
                return Fail<IEnumerable<StaffDto>>("Không tìm th?y nhân viên nào.");
            }
            var staffDtos = _mapper.Map<IEnumerable<StaffDto>>(staffList);
            return Success(staffDtos);
        }

        public async Task<ServiceResponse<IEnumerable<StaffDto>>> GetStaffByFacilityIdAsync(int facilityId)
        {
            var facility = await _facilityRepository.GetByIdAsync(facilityId);
            if (facility == null)
            {
                return Fail<IEnumerable<StaffDto>>($"Không tìm th?y co s? v?i ID '{facilityId}'.");
            }

            var staffList = await _staffRepository.GetStaffByFacilityIdAsync(facilityId);
            if (staffList == null || !staffList.Any())
            {
                return Fail<IEnumerable<StaffDto>>($"Không tìm th?y nhân viên nào cho co s? ID '{facilityId}'.");
            }
            var staffDtos = _mapper.Map<IEnumerable<StaffDto>>(staffList);
            return Success(staffDtos);
        }

        public async Task<ServiceResponse<StaffDto>> GetStaffByUIdAsync(int uId)
        {
            var staff = await _staffRepository.GetByUIdAsync(uId);
            if (staff == null)
            {
                return Fail<StaffDto>($"Không tìm th?y nhân viên v?i UId '{uId}'.");
            }
            var staffDto = _mapper.Map<StaffDto>(staff);
            return Success(staffDto);
        }

        public async Task<ServiceResponse<string>> UpdateStaffAsync(int uId, UpdateStaffDto dto)
        {
            var staffToUpdate = await _staffRepository.GetByUIdAsync(uId);
            if (staffToUpdate == null)
            {
                return Fail<string>("Không tìm th?y nhân viên d? c?p nh?t.");
            }

            if (staffToUpdate.UIdNavigation == null)
            {
                return Fail<string>("Thông tin ngu?i dùng liên k?t không t?n t?i.");
            }

            var oldFacId = staffToUpdate.FacId;
            string? oldImageUrl = staffToUpdate.Image;
            string? newImageUrl = null;

            try
            {
                if (dto.ImageFile != null)
                {
                    const string subFolderName = "StaffImages";
                    var (isValid, errorMessage) = ImageUpload.ValidateImage(dto.ImageFile);
                    if (!isValid)
                    {
                        return Fail<string>(errorMessage);
                    }

                    newImageUrl = await ImageUpload.SaveImageAsync(dto.ImageFile, _env.WebRootPath, subFolderName);
                    if (newImageUrl == null)
                    {
                        throw new InvalidOperationException("L?i khi luu file ?nh m?i.");
                    }

                    if (!string.IsNullOrEmpty(oldImageUrl))
                    {
                        ImageUpload.DeleteImage(oldImageUrl, _env.WebRootPath);
                    }
                    staffToUpdate.Image = newImageUrl;
                }
                else if (dto.RemoveImage && string.IsNullOrEmpty(dto.ImageFile?.FileName))
                {
                    if (!string.IsNullOrEmpty(oldImageUrl))
                    {
                        ImageUpload.DeleteImage(oldImageUrl, _env.WebRootPath);
                        staffToUpdate.Image = null;
                    }
                }

                if (!string.IsNullOrEmpty(dto.Email)) staffToUpdate.UIdNavigation.UEmail = dto.Email;
                if (!string.IsNullOrEmpty(dto.Status)) staffToUpdate.UIdNavigation.UStatus = dto.Status;
                if (!string.IsNullOrEmpty(dto.Name)) staffToUpdate.Name = dto.Name;
                if (!string.IsNullOrEmpty(dto.Phone)) staffToUpdate.Phone = dto.Phone;
                if (dto.Dob.HasValue) staffToUpdate.Dob = dto.Dob.Value;

                if (dto.FacId.HasValue)
                {
                    var facility = await _facilityRepository.GetByIdAsync(dto.FacId.Value);
                    if (facility == null)
                    {
                        return Fail<string>($"Không tìm th?y co s? v?i FacId '{dto.FacId.Value}'. Vui lòng cung c?p FacId h?p l?.");
                    }
                    staffToUpdate.FacId = dto.FacId.Value;
                }
                else if (staffToUpdate.FacId.HasValue)
                {
                    staffToUpdate.FacId = null;
                }

                if (dto.StartTime.HasValue) staffToUpdate.StartTime = dto.StartTime.Value;
                else if (staffToUpdate.StartTime.HasValue) { staffToUpdate.StartTime = null; }

                if (dto.EndTime.HasValue) staffToUpdate.EndTime = dto.EndTime.Value;
                else if (staffToUpdate.EndTime.HasValue) { staffToUpdate.EndTime = null; }

                if (staffToUpdate.StartTime.HasValue && staffToUpdate.EndTime.HasValue && staffToUpdate.StartTime.Value > staffToUpdate.EndTime.Value)
                {
                    return Fail<string>("Th?i gian b?t d?u không th? sau th?i gian k?t thúc.");
                }

                await _staffRepository.UpdateStaffAsync(staffToUpdate);
                var updatedStaffDto = _mapper.Map<StaffDto>(staffToUpdate);

                if (oldFacId.HasValue && oldFacId.Value != staffToUpdate.FacId)
                {
                    var messageOld = $"Nhân viên '{staffToUpdate.Name}' (ID: {uId}) dã du?c chuy?n kh?i co s? c?a b?n.";
                    await _hubContext.Clients.Group($"facility-{oldFacId.Value}").SendAsync("ReceiveNotification", messageOld);
                    await _hubContext.Clients.Group($"facility-{oldFacId.Value}").SendAsync("StaffDeleted", uId);
                }
                if (staffToUpdate.FacId.HasValue)
                {
                    var messageNew = $"Nhân viên '{staffToUpdate.Name}' (ID: {uId}) dã du?c c?p nh?t thông tin.";
                    await _hubContext.Clients.Group($"facility-{staffToUpdate.FacId.Value}").SendAsync("ReceiveNotification", messageNew);
                    await _hubContext.Clients.Group($"facility-{staffToUpdate.FacId.Value}").SendAsync("StaffUpdated", updatedStaffDto);
                }
                else
                {
                    var message = $"Nhân viên '{staffToUpdate.Name}' (ID: {uId}) hi?n không thu?c co s? nào.";
                    await _hubContext.Clients.Group("Admin").SendAsync("ReceiveNotification", message);
                }

                return Success("C?p nh?t thông tin nhân viên thành công.");
            }
            catch (Exception ex)
            {
                if (newImageUrl != null)
                {
                    ImageUpload.DeleteImage(newImageUrl, _env.WebRootPath);
                }

                return Fail<string>($"Ðã x?y ra l?i khi c?p nh?t: {ex.Message}");
            }
        }

        public async Task<ServiceResponse<string>> DeleteStaffAsync(int uId)
        {
            var staffToDelete = await _staffRepository.GetByUIdAsync(uId);
            if (staffToDelete == null)
            {
                return Fail<string>("Không tìm th?y nhân viên d? xóa.");
            }

            var facId = staffToDelete.FacId;
            var staffName = staffToDelete.Name;
            if (!string.IsNullOrEmpty(staffToDelete.Image))
            {
                ImageUpload.DeleteImage(staffToDelete.Image, _env.WebRootPath);
            }

            await _staffRepository.DeleteStaffAsync(staffToDelete);
            if (facId.HasValue)
            {
                var message = $"Nhân viên '{staffName}' (ID: {uId}) dã b? xóa kh?i co s? c?a b?n.";
                await _hubContext.Clients.Group($"facility-{facId.Value}").SendAsync("ReceiveNotification", message);
                await _hubContext.Clients.Group($"facility-{facId.Value}").SendAsync("StaffDeleted", uId);
            }

            return Success("Xóa nhân viên thành công.");
        }

        private ServiceResponse<T> Fail<T>(string msg) => new() { Success = false, Message = msg };
        private ServiceResponse<T> Success<T>(T data, string msg = "") => new() { Success = true, Data = data, Message = msg };
        private ServiceResponse<string> Success(string msg) => new() { Success = true, Message = msg };

        public async Task<ServiceResponse<List<Staff>>> GetStaffByFieldOwnerIdAsync(int fieldOwnerId)
        {
            var response = new ServiceResponse<List<Staff>>();

            try
            {
                var staff = await _staffRepository.GetStaffByFieldOwnerIdAsync(fieldOwnerId);

                if (staff == null || !staff.Any())
                {
                    response.Success = false;
                    response.Message = "Không tìm th?y staff nào cho field owner này.";
                    return response;
                }

                response.Data = staff;
                response.Message = $"Tìm th?y {staff.Count} staff.";
                response.Success = true;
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
