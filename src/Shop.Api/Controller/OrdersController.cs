using Microsoft.AspNetCore.Mvc;
using Shop.Application.Services;
using System.Threading.Tasks;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly OrderApplicationService _orderService;

    // Hàm khởi tạo chuẩn chỉnh, không thiếu dấu ngoặc
    public OrdersController(OrderApplicationService orderService)
    {
        _orderService = orderService;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest request)
    {
        var orderId = await _orderService.CreateOrderAsync(request.CustomerName, request.TotalAmount);

        return Ok(new { Message = "Đơn hàng đã được cất vào két sắt SQL Server thành công!", OrderId = orderId });
    }
}

public class CreateOrderRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
}