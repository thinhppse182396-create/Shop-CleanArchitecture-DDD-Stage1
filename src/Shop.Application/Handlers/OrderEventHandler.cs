using MediatR;
using Hangfire;
using Microsoft.Extensions.Logging;
using Shop.Domain.Events;
using System.Threading;       
using System.Threading.Tasks; 

namespace Shop.Application.Handlers;

public class OrderEventHandler : INotificationHandler<OrderPlacedEvent>,
	INotificationHandler<OrderCancelledEvent>
{
	private readonly IBackgroundJobClient _backgroundJobs;
	private readonly ILogger<OrderEventHandler> _logger;

	public OrderEventHandler(IBackgroundJobClient backgroundJobs, ILogger<OrderEventHandler> logger)
	{
		_backgroundJobs = backgroundJobs;
		_logger = logger;
	}

	// 1. KHI NGHE THẤY SỰ KIỆN: ORDER PLACED
	public Task Handle(OrderPlacedEvent notification, CancellationToken cancellationToken)
	{
		_logger.LogInformation("[Event Bắt Được] Đơn hàng {OrderId} vừa tạo. Đang ném job gửi Email vào Hangfire...", notification.OrderId);

		// Quăng cho Hangfire chạy ngầm, không bắt API phải đợi!
		_backgroundJobs.Enqueue(() => SendEmail(notification.CustomerName));

		return Task.CompletedTask;
	}

	// 2. KHI NGHE THẤY SỰ KIỆN: ORDER CANCELLED
	public Task Handle(OrderCancelledEvent notification, CancellationToken cancellationToken)
	{
		_logger.LogInformation("[Event Bắt Được] Đơn {OrderId} vừa hủy. Đang ném job Hoàn tiền vào Hangfire...", notification.OrderId);

		// Quăng cho Hangfire chạy ngầm
		_backgroundJobs.Enqueue(() => ProcessRefund(notification.CustomerName, notification.TotalAmount));

		return Task.CompletedTask;
	}

	// --- CÁC HÀM THỰC THI NGẦM CỦA HANGFIRE ---

	// Lưu ý: Hàm này phải là public để Hangfire có thể gọi được
	public void SendEmail(string customerName)
	{
		// Trong thực tế, chỗ này ông sẽ gọi MailKit hoặc SendGrid API
		_logger.LogInformation("✉️ [Hangfire] Bắt đầu gửi email cảm ơn tới {CustomerName}...", customerName);
		System.Threading.Thread.Sleep(3000); // Giả lập độ trễ mạng 3 giây
		_logger.LogInformation("✉️ [Hangfire] Đã gửi email thành công cho {CustomerName}!", customerName);
	}

	public void ProcessRefund(string customerName, decimal amount)
	{
		// Thực tế sẽ gọi Momo, VNPay hoặc Stripe API
		_logger.LogInformation("💸 [Hangfire] Kết nối cổng thanh toán hoàn {Amount} cho {CustomerName}...", amount, customerName);
		System.Threading.Thread.Sleep(5000); // Giả lập độ trễ ngân hàng 5 giây
		_logger.LogInformation("💸 [Hangfire] Hoàn tiền thành công!");
	}

}