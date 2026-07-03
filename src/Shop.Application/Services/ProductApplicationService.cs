using Microsoft.Extensions.Caching.Memory;
using Hangfire;
using System;
using System.Threading.Tasks;
using Shop.Application.Interfaces; // ◄ Đổi thành using cái này

namespace Shop.Application.Services;

public class ProductApplicationService
{
    private readonly IAppDbContext _context; // ◄ Đổi từ AppDbContext sang IAppDbContext
    private readonly IMemoryCache _cache;
    private readonly IBackgroundJobClient _backgroundJobs;

    public ProductApplicationService(
        IAppDbContext context, // ◄ Đổi ở đây luôn
        IMemoryCache cache,
        IBackgroundJobClient backgroundJobs)
    {
        _context = context;
        _cache = cache;
        _backgroundJobs = backgroundJobs;
    }

    public async Task<object?> GetProductWithCacheAsync(Guid id)
    {
        string cacheKey = $"product-{id}";

        if (!_cache.TryGetValue(cacheKey, out object? product))
        {
            // Cú pháp FindAsync qua Set của Interface
            product = await _context.Set<Shop.Domain.Entities.Product>().FindAsync(id);
            // 💡 LƯU Ý: Nếu class Product của ông nằm ở chỗ khác, nhớ sửa lại đường dẫn domain cho đúng nhé!

            if (product != null)
            {
                var cacheOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(5));
                _cache.Set(cacheKey, product, cacheOptions);
            }
        }

        return product;
    }

    public void TriggerTestBackgroundJob()
    {
        _backgroundJobs.Enqueue(() => Console.WriteLine($"[HANGFIRE] Đã gửi Email báo cáo doanh thu từ Application Service lúc {DateTime.Now} !"));
    }
}