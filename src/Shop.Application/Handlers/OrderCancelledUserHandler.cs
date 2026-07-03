using MediatR;
using Microsoft.Extensions.Logging;
using Shop.Domain.Events;
using System.Threading;
using System.Threading.Tasks;

// Đảm bảo namespace này trùng với cấu trúc thư mục tầng Application của ông
namespace Shop.Application.Handlers;

public class OrderCancelledUserHandler : INotificationHandler<OrderCancelledEvent>
{
    private readonly ILogger<OrderCancelledUserHandler> _logger;

    public OrderCancelledUserHandler(ILogger<OrderCancelledUserHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(OrderCancelledEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation("👤 [User Module Context] Nhận tín hiệu đơn hàng {OrderId} bị hủy từ Order Module.", notification.OrderId);
        return Task.CompletedTask;
    }
}