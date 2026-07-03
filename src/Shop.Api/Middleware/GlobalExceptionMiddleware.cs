using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;

namespace Shop.Api.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Một lỗi nghiêm trọng đã xảy ra:{Message}",ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }
    public static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType ="application/json";

        context.Response.StatusCode =(int)HttpStatusCode.InternalServerError;

        var response = new
        {
            StatusCode = context.Response.StatusCode,
            Message = "Hệ thống đang bận hoặc có sự cố xảy ra. Vui lòng thử lại sau ít phút ông Thịnh ơi!",
            Detailed = exception.Message
        };
        var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        return context.Response.WriteAsync(JsonSerializer.Serialize(response, jsonOptions));
    }

}