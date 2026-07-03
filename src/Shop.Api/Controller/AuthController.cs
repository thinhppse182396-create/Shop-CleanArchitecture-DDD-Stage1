using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Security.Cryptography; // Để dùng hàm Random mã hóa
using Microsoft.EntityFrameworkCore;
using Shop.Application.Interfaces;
using Shop.Domain.Entities;
using System;
using System.Threading.Tasks;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
	private readonly IConfiguration _config;
	private readonly IAppDbContext _context;

	public AuthController(IConfiguration config, IAppDbContext context)
	{
		_config = config;
		_context = context;
	}

	[HttpPost("login")]
	public async Task<IActionResult> Login([FromBody] LoginRequest request)
	{
		// 1. Xuống DB tìm xem có ông nào tên và mật khẩu thế này không
		var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == request.Username && u.Password == request.Password);
		if (user == null) return Unauthorized("Sai tài khoản hoặc mật khẩu rồi ông ơi!");

		// 2. Tạo vé cổng (Access Token) sống ngắn hạn (15 phút)
		var accessToken = GenerateAccessToken(user);

		// 3. Tạo thẻ ngầm (Refresh Token) ngẫu nhiên, sống 7 ngày
		var refreshToken = GenerateRefreshToken();
		user.RefreshToken = refreshToken;
		user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);

		// Lưu thẻ ngầm vào Database để đối chiếu sau này
		await _context.SaveChangesAsync();

		return Ok(new
		{
			AccessToken = accessToken,
			RefreshToken = refreshToken
		});
	}
	[HttpPost("refresh-token")]
	public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
	{
		// 1. Dùng búa gõ vỡ cái Access Token cũ ra để lấy thông tin (dù nó đã hết hạn)
		var principal = GetPrincipalFromExpiredToken(request.AccessToken);
		if (principal == null) return BadRequest("Access Token không hợp lệ hoặc bị lỗi!");

		// Lấy tên Username từ trong cái vé cũ
		var username = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

		// 2. Chạy xuống DB tìm xem có ông nào tên này không
		var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

		// 3. Vòng bảo mật lõi: Đối chiếu Thẻ ngầm xem có khớp không và còn hạn không?
		if (user == null ||
			user.RefreshToken != request.RefreshToken ||
			user.RefreshTokenExpiryTime <= DateTime.UtcNow)
		{
			return BadRequest("Thẻ gia hạn đã hết hạn hoặc bị sai. Bắt buộc phải Login lại từ đầu ông ơi!");
		}

		// 4. Nếu qua ải thành công, cấp ngay cho cặp vé mới tinh để dùng tiếp
		var newAccessToken = GenerateAccessToken(user);
		var newRefreshToken = GenerateRefreshToken();

		user.RefreshToken = newRefreshToken;
		user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7); // Gia hạn tiếp 7 ngày

		await _context.SaveChangesAsync();

		return Ok(new
		{
			AccessToken = newAccessToken,
			RefreshToken = newRefreshToken
		});
	}

	// --- HÀM TIỆN ÍCH DÙNG ĐỂ ĐỌC VÉ CŨ ---
	private ClaimsPrincipal? GetPrincipalFromExpiredToken(string token)
	{
		var jwtSettings = _config.GetSection("JwtSettings");
		var tokenValidationParameters = new TokenValidationParameters
		{
			ValidateAudience = true,
			ValidateIssuer = true,
			ValidIssuer = jwtSettings["Issuer"],
			ValidAudience = jwtSettings["Audience"],
			ValidateIssuerSigningKey = true,
			IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Secret"]!)),
			ValidateLifetime = false // 🔥 QUAN TRỌNG: Cố tình bỏ qua lỗi hết hạn để đọc ruột vé
		};

		var tokenHandler = new JwtSecurityTokenHandler();
		var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out SecurityToken securityToken);

		if (securityToken is not JwtSecurityToken jwtSecurityToken ||
			!jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
			throw new SecurityTokenException("Phát hiện Token giả mạo!");

		return principal;
	}
	// 🎁 BONUS API TẠO DATA NHANH: Dùng để tạo 1 user test cho nhanh khỏi phải mở SQL
	[HttpPost("seed-user")]
	public async Task<IActionResult> SeedUser()
	{
		if (await _context.Users.AnyAsync()) return BadRequest("Đã có user rồi, không cần tạo thêm đâu!");

		var newUser = new User
		{
			Id = Guid.NewGuid(),
			Username = "admin",
			Password = "123" // Đi làm thực tế chỗ này phải băm (Hash) mật khẩu nhé
		};

		_context.Users.Add(newUser);
		await _context.SaveChangesAsync();
		return Ok("Đã tạo tài khoản test thành công (admin/123)!");
	}

	// --- CÁC HÀM TIỆN ÍCH DÙNG CHUNG ---

	private string GenerateAccessToken(User user)
	{
		var jwtSettings = _config.GetSection("JwtSettings");
		var key = Encoding.UTF8.GetBytes(jwtSettings["Secret"]!);

		var claims = new[]
		{
			new Claim(JwtRegisteredClaimNames.Sub, user.Username),
			new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
			new Claim("UserId", user.Id.ToString())
		};

		var token = new JwtSecurityToken(
			issuer: jwtSettings["Issuer"],
			audience: jwtSettings["Audience"],
			claims: claims,
			expires: DateTime.UtcNow.AddMinutes(15), // Vé cổng chỉ sống 15 phút
			signingCredentials: new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256)
		);

		return new JwtSecurityTokenHandler().WriteToken(token);
	}

	private static string GenerateRefreshToken()
	{
		var randomNumber = new byte[64]; // Tạo 64 byte ngẫu nhiên
		using var rng = RandomNumberGenerator.Create();
		rng.GetBytes(randomNumber);
		return Convert.ToBase64String(randomNumber);
	}
}

public class LoginRequest
{
	public string Username { get; set; } = string.Empty;
	public string Password { get; set; } = string.Empty;
}
public class RefreshTokenRequest
{
	public string AccessToken { get; set; } = string.Empty;
	public string RefreshToken { get; set; } = string.Empty;
}