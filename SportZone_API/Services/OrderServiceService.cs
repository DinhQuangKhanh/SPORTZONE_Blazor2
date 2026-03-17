using Microsoft.AspNetCore.Mvc;
using SportZone.Shared.DTOs;
using SportZone_API.Repositories.Interfaces;
using SportZone_API.Repository.Interfaces;
using SportZone_API.Services.Interfaces;
using SportZone_API.Hubs;
using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;
using System;
using System.Linq;

namespace SportZone_API.Services
{
    public class OrderServiceService : IOrderServiceService
    {
        private readonly IOrderServiceRepository _orderServiceRepository;
        private readonly IOrderRepository _orderRepository;
        private readonly IHubContext<NotificationHub> _hubContext;

        public OrderServiceService(
            IOrderServiceRepository orderServiceRepository,
            IOrderRepository orderRepository,
            IHubContext<NotificationHub> hubContext)
        {
            _orderServiceRepository = orderServiceRepository;
            _orderRepository = orderRepository;
            _hubContext = hubContext;
        }

        public async Task<OrderServiceDTO> AddServiceToOrderAsync(OrderServiceCreateDTO orderServiceDto)
        {
            try
            {
                if (orderServiceDto.Quantity <= 0)
                    throw new ArgumentException("S? lu?ng d?ch v? ph?i l?n hon 0");
                var orderService = await _orderServiceRepository.CreateOrderServiceAsync(orderServiceDto);
                var order = await _orderRepository.GetOrderByIdAsync(orderService.OrderId);
                if (order != null)
                {
                    var serviceName = orderService?.ServiceName ?? "D?ch v?";
                    var managerMessage = $"{serviceName} dã du?c thêm vào don hàng {order.OrderId}!";
                    await _hubContext.Clients.Group($"facility-{order.FacId}").SendAsync("ReceiveNotification", managerMessage);
                    if (order.UId.HasValue)
                    {
                        var customerMessage = $"Ðon hàng c?a b?n (ID: {order.OrderId}) dã du?c c?p nh?t thêm d?ch v? {serviceName}.";
                        await _hubContext.Clients.User(order.UId.Value.ToString()).SendAsync("ReceiveNotification", customerMessage);
                    }
                }
                return orderService;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi thêm d?ch v? vào don hàng: {ex.Message}", ex);
            }
        }

        public async Task<OrderServiceDTO?> GetOrderServiceByIdAsync(int orderServiceId)
        {
            try
            {
                if (orderServiceId <= 0)
                    throw new ArgumentException("OrderService ID không h?p l?");

                return await _orderServiceRepository.GetOrderServiceByIdAsync(orderServiceId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y thông tin OrderService: {ex.Message}", ex);
            }
        }

        public async Task<IEnumerable<OrderServiceDTO>> GetOrderServicesByOrderIdAsync(int orderId)
        {
            try
            {
                if (orderId <= 0)
                    throw new ArgumentException("Order ID không h?p l?");

                return await _orderServiceRepository.GetOrderServicesByOrderIdAsync(orderId);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi l?y danh sách services trong order: {ex.Message}", ex);
            }
        }

        public async Task<OrderServiceDTO?> UpdateOrderServiceAsync(int orderServiceId, OrderServiceUpdateDTO updateDto)
        {
            try
            {
                if (orderServiceId <= 0)
                    throw new ArgumentException("OrderService ID không h?p l?");
                if (updateDto.Quantity.HasValue && updateDto.Quantity.Value < 0)
                    throw new ArgumentException("S? lu?ng d?ch v? không th? nh? hon 0");
                var existingOrderService =  await _orderServiceRepository.GetOrderServiceByIdAsync(orderServiceId);
                if (existingOrderService == null)
                    throw new ArgumentException("OrderService không t?n t?i");

                var updateOrderService = await _orderServiceRepository.UpdateOrderServiceAsync(orderServiceId, updateDto);
                return updateOrderService;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi c?p nh?t thông tin OrderService: {ex.Message}", ex);
            }
        }

        public async Task<bool> RemoveServiceFromOrderAsync(int orderServiceId)
        {
            try
            {
                if (orderServiceId <= 0)
                    throw new ArgumentException("OrderService ID không h?p l?");
                var existingOrderService = await _orderServiceRepository.GetOrderServiceByIdAsync(orderServiceId);
                if (existingOrderService == null)
                    throw new ArgumentException("OrderService không t?n t?i");
                var order = await _orderRepository.GetOrderByIdAsync(existingOrderService.OrderId);
                if (order == null)
                    throw new ArgumentException("Không tìm th?y don hàng c?a d?ch v? này");
                var serviceName = existingOrderService?.ServiceName ?? "D?ch v?";
                var result = await _orderServiceRepository.DeleteOrderServiceAsync(orderServiceId);
                if (result)
                {
                    var managerMessage = $"{serviceName} dã b? xóa kh?i don hàng {order.OrderId}.";
                    await _hubContext.Clients.Group($"facility-{order.FacId}").SendAsync("ReceiveNotification", managerMessage);
                    if (order.UId.HasValue)
                    {
                        var customerMessage = $"Ðon hàng c?a b?n (ID: {order.OrderId}) dã du?c c?p nh?t, {serviceName} dã b? xóa.";
                        await _hubContext.Clients.User(order.UId.Value.ToString()).SendAsync("ReceiveNotification", customerMessage);
                    }
                }
                return result;
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi xóa service kh?i order: {ex.Message}", ex);
            }
        }
    }
}
