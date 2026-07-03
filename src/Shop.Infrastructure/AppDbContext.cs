using Microsoft.EntityFrameworkCore;
using Shop.Domain.Entities;
using Shop.Application.Interfaces;
using MediatR; // ◄ Thêm cái này
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Shop.Infrastructure;

public class AppDbContext : DbContext, IAppDbContext
{
    private readonly IPublisher _publisher; // Thằng đưa thư của MediatR

    // Sửa lại Constructor để chích IPublisher vào
    public AppDbContext(DbContextOptions<AppDbContext> options, IPublisher publisher) : base(options)
    {
        _publisher = publisher;
    }

    public DbSet<Order> Orders { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<User> Users { get; set; }

    // ... (Giữ nguyên đoạn OnModelCreating của ông) ...

    // 🔥 GHI ĐÈ HÀM LƯU DỮ LIỆU ĐỂ BẮN SỰ KIỆN
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // 1. Quét tìm tất cả các Order đang có chứa Event
        var domainEntities = ChangeTracker
            .Entries<Order>()
            .Where(x => x.Entity.DomainEvents != null && x.Entity.DomainEvents.Any())
            .ToList();

        // 2. Gom tất cả Event lại thành 1 cục
        var domainEvents = domainEntities
            .SelectMany(x => x.Entity.DomainEvents)
            .ToList();

        // 3. Xóa sạch Event trong Entity để tránh bắn đúp
        domainEntities.ForEach(entity => entity.Entity.ClearDomainEvents());

        // 4. Lưu thay đổi trạng thái đơn hàng xuống Database trước
        var result = await base.SaveChangesAsync(cancellationToken);

        // 5. Sau khi DB đã lưu thành công, cầm loa MediatR hét lên!
        foreach (var domainEvent in domainEvents)
        {
            // Ép kiểu về INotification vì MediatR chỉ hiểu INotification
            await _publisher.Publish((INotification)domainEvent, cancellationToken);
        }

        return result;
    }
}