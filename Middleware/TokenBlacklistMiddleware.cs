using System.Text.Json;
using remarket_backend.Models;
using remarket_backend.Services;

public class TokenBlacklistMiddleware
{
    private readonly RequestDelegate _next;

    public TokenBlacklistMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IAuthService authService)
    {
        string authHeader = context.Request.Headers["Authorization"];

        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
        {
            var token = authHeader.Substring(7);
            string accessToken = null;

            if (await authService.IsTokenBlacklisted(token))
            {
                context.Response.StatusCode = 401; // Unauthorized
                context.Response.ContentType = "application/json";

                // GlobalExceptionMiddleware နဲ့ Format တူအောင် ApiResponse ကို သုံးမယ်
                var apiError = new ApiError { Code = "TOKEN_REVOKED", Details = "Token is blacklisted. Please login again." };
                var response = new ApiResponse<object>(false, "Unauthorized Access", null, apiError, context.Request.Path);

                var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
                await context.Response.WriteAsync(JsonSerializer.Serialize(response, options));
                return;
            }
        }

        await _next(context);
    }
}