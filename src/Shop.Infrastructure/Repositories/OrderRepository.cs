using Shop.Domain.Entities;
using Shop.Application.Interfaces;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging;
using Hangfire;
using Shop.Domain.Events;
using System; // ◄ Cần thêm System để nhận diện kiểu dữ liệu Guid

namespace Shop.Infrastructure.Repositories;

public class DomainEventNotification : INotification
{
    public IDomainEvent DomainEvent { get; }
    public DomainEventNotification(IDomainEvent domainEvent)
    {
        DomainEvent = domainEvent;
    }
}

public class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _context;
    private readonly IMediator _mediator;

    public OrderRepository(AppDbContext context, IMediator mediator)
    {
        _context = context;
        _mediator = mediator;
    }

    public async Task AddAsync(Order order)
    {
        System.Console.WriteLine("\n=== [KHÚC 1] Đang chạy hàm AddAsync trong Repository ===");

        await _context.Orders.AddAsync(order);
        await _context.SaveChangesAsync();

        System.Console.WriteLine($"👉 Số lượng Event đang có trong Order: {order.DomainEvents.Count}");

        foreach (var domainEvent in order.DomainEvents)
        {
            System.Console.WriteLine($"👉 Đang bọc Event: {domainEvent.GetType().Name} và bắn qua MediatR...");
            var notification = new DomainEventNotification(domainEvent);
            await _mediator.Publish(notification);
        }

        order.ClearDomainEvents();
        System.Console.WriteLine("=== Hết hàm AddAsync ===\n");
    }

    // 🔥 ĐÃ BỐC HÀM NÀY NHÉT VÀO ĐÚNG TRONG CLASS ORDERREPOSITORY:
    public async Task<Order?> GetByIdAsync(Guid id)
    {
        return await _context.Orders.FindAsync(id);
    }
} // ◄ Dấu đóng Class OrderRepository nằm ở đây

public class OrderPlacedEventHandler : INotificationHandler<DomainEventNotification>
{
    private readonly ILogger<OrderPlacedEventHandler> _logger;

    public OrderPlacedEventHandler(ILogger<OrderPlacedEventHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(DomainEventNotification notification, CancellationToken cancellationToken)
    {
        System.Console.WriteLine("\n=== [KHÚC 2] MediatR đã thính nhạy bắt được Wrapper Notification! ===");

        if (notification.DomainEvent is OrderPlacedEvent orderEvent)
        {
            System.Console.WriteLine("🎯 Xác nhận Event bên trong đúng là OrderPlacedEvent! Tiến hành Enqueue vào Hangfire...");
            BackgroundJob.Enqueue(() => EmailService.GửiEmailXácNhậnNgầm(orderEvent.CustomerName, orderEvent.OrderId));
        }
        else
        {
            System.Console.WriteLine($"⚠️ Cảnh báo: Event bên trong kiểu là {notification.DomainEvent.GetType().Name}, không khớp with OrderPlacedEvent!");
        }

        return Task.CompletedTask;
    }
}

public static class EmailService
{
    public static void GửiEmailXácNhậnNgầm(string customerName, System.Guid orderId)
    {
        System.Console.WriteLine($"\n🔥 [KHÚC 3 - HANGFIRE WORKER] Đã bốc được Job và chạy thành công cho đơn hàng {orderId}!\n");
    }
}