using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Threading.Tasks;
using Shop.Application.Services; // ◄ Nhớ using cái này nha ông

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("FixedWindowPolicy")]
[Authorize]
public class ProductsController : ControllerBase
{
	private readonly ProductApplicationService _productService;

	// Giờ Controller chỉ phụ thuộc duy nhất vào tầng Application Service
	public ProductsController(ProductApplicationService productService)
	{
		_productService = productService;
	}

	[HttpGet("{id}")]
	public async Task<IActionResult> GetProductDetails(Guid id)
	{
		// Gọi xuống tầng Application xử lý Cache hộ, API không thèm quan tâm nữa
		var product = await _productService.GetProductWithCacheAsync(id);

		if (product == null) return NotFound("Không tìm thấy sản phẩm này ông ơi!");

		return Ok(product);
	}

	[HttpPost("test-hangfire")]
	public IActionResult TestBackgroundJob()
	{
		// Gọi xuống tầng Application ra lệnh chạy Job ngầm
		_productService.TriggerTestBackgroundJob();

		return Ok("Đã giao việc cho phụ bếp từ tầng Application, sếp cứ yên tâm đi chơi!");
	}
}