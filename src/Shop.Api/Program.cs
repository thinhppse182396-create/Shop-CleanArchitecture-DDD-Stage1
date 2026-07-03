using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure;
using Shop.Application.Interfaces;
using Shop.Infrastructure.Repositories;
using Shop.Api.Middleware;
using Shop.Application.Services;
using Serilog;
using Hangfire;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

var jwtSettings = builder.Configuration.GetSection("JwtSettings");
// 🛠️ FIX 1: Thêm dấu chấm phẩy ; vào cuối dòng này
var secretKey = Encoding.UTF8.GetBytes(jwtSettings["Secret"]!);

Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [{XRequestId}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();
builder.Host.UseSerilog();

builder.Services.AddHangfire(configuration => configuration
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHangfireServer();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(Shop.Application.Interfaces.IOrderRepository).Assembly);
    cfg.RegisterServicesFromAssembly(typeof(Shop.Infrastructure.Repositories.OrderRepository).Assembly);
});

builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<OrderApplicationService>();
builder.Services.AddMemoryCache();

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter(policyName: "FixedWindowPolicy", fixedOptions =>
    {
        fixedOptions.PermitLimit = 5;
        fixedOptions.Window = TimeSpan.FromSeconds(10);
        fixedOptions.QueueLimit = 0;
    });
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// 🛠️ FIX 2: Thêm chữ 'options =>' và thêm 'DefaultScheme' để chống nổ lỗi 500
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options => {
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(secretKey),
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<OrderApplicationService>();

builder.Services.AddScoped<ProductApplicationService>();

builder.Services.AddMemoryCache();
builder.Services.AddScoped<IAppDbContext>(provider =>
{
    return provider.GetRequiredService<AppDbContext>();
});
// Lắp ống nghe Health Check và chỉ định khám cho cái AppDbContext
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("SQL_Server_Database_Check");
// Đăng ký Distributed Cache chuẩn Redis (hiện tại chạy trên RAM, đổi sang Redis trong 3 giây cấu hình)
builder.Services.AddDistributedMemoryCache();

var app = builder.Build();

app.UseHangfireDashboard();
app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseMiddleware<RequestIdMiddleware>();
app.UseRateLimiter();

app.MapGet("/", () => "Shop API net10.0 đang chạy ngon lành Thịnh ơi!");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// 🛠️ FIX 3: Đảo lại thứ tự cho đúng chuẩn (Authentication đứng trước)
app.UseAuthentication(); // ◄ Hỏi xem "Mày là ai?" (Kiểm tra vé)
app.UseAuthorization();  // ◄ Hỏi xem "Mày có quyền gì?" (Kiểm tra quyền VIP)

app.MapControllers();
app.MapHealthChecks("/health");
app.Run();