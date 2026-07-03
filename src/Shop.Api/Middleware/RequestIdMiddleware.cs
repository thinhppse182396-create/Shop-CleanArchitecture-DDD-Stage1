using Microsoft.AspNetCore.Http;
using Serilog.Context;
using System;
using System.Threading.Tasks;

namespace Shop.Api.Middleware;

public class RequestIdMiddleware
{
    private readonly RequestDelegate _next;

    public RequestIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }
    public async Task InvokeAsync (HttpContext context)
    {
        string requestId = Guid.NewGuid().ToString();

        context.Response.Headers.Append("X-Request-ID", requestId);

        using (LogContext.PushProperty("X-Request-ID", requestId)) 
        {
            await _next(context);
        }
    }
}
