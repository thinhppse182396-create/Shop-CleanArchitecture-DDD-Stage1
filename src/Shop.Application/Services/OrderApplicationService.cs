using Shop.Application.Interfaces;
using Shop.Domain.Entities;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace Shop.Application.Services;

public class OrderApplicationService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IDistributedCache _cache;

    public OrderApplicationService(IOrderRepository orderRepository, IDistributedCache cache)
    {
        _orderRepository = orderRepository;
        _cache = cache;
    }

    public async Task<Guid> CreateOrderAsync(string customerName, decimal totalAmount)
    {
        var order = Order.Place(customerName, totalAmount);
        await _orderRepository.AddAsync(order);
        return order.Id;
    }

    // 🔥 ÔNG THÊM KHỐI CODE NÀY VÀO ĐỂ HOÀN THÀNH LOGIC REDIS CACHE:
    public async Task<Order?> GetOrderByIdAsync(Guid orderId)
    {
        string cacheKey = $"order:{orderId}";

        // 1. Thử lục trong Cache xem có hàng không
        var cachedData = await _cache.GetStringAsync(cacheKey);
        if (!string.IsNullOrEmpty(cachedData))
        {
            // Nếu có, chuyển từ chuỗi Json ngược thành Object và trả về ngay (Không thèm xuống DB)
            return JsonSerializer.Deserialize<Order>(cachedData);
        }

        // 2. Nếu Cache hụt (Cache Miss), lúc này mới phải xuống DB quét tìm
        var order = await _orderRepository.GetByIdAsync(orderId);

        // 3. Nếu tìm thấy trong DB, nạp nó ngược lại vào Cache cho lần sau dùng ké
        if (order != null)
        {
            var cacheOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) // Cho sống tạm 5 phút
            };
            var serializedData = JsonSerializer.Serialize(order);
            await _cache.SetStringAsync(cacheKey, serializedData, cacheOptions);
        }

        return order;
    }
}