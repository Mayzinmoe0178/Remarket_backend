using System.Net;
using System.Text.Json;
using remarket_backend.Models;

namespace remarket_backend.Middlewares
{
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
                // Error log  format 
                _logger.LogError(ex, "Unhandled Exception at {Path}: {Message}", context.Request.Path, ex.Message);
                await HandleExceptionAsync(context, ex);
            }
        }

        private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

            // ApiError object 
            var apiError = new ApiError
            {
                Code = "INTERNAL_SERVER_ERROR",
                Details = exception.Message 
            };

            // ApiResponse Constructor 'response
            // constructor: (success, message, data, error, path)
            var response = new ApiResponse<object>(
                false,
                "Internal Server Error. Please try again later.",
                null,
                apiError,
                context.Request.Path
            );

           
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true 
            };

            var jsonResult = JsonSerializer.Serialize(response, options);
            await context.Response.WriteAsync(jsonResult);
        }
    }
}