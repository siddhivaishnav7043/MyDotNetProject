using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using FluentValidation;

namespace WebApi.Middleware
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;

        public GlobalExceptionMiddleware(
            RequestDelegate next,
            ILogger<GlobalExceptionMiddleware> logger)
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
                _logger.LogError(ex, "An error occurred");
                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception ex)
        {
            var statusCode = StatusCodes.Status500InternalServerError;
            var message = "Internal server error";
            object? errors = null;

            switch (ex)
            {
                case ValidationException validationEx:
                    statusCode = StatusCodes.Status400BadRequest;
                    message = "Validation failed";

                    errors = validationEx.Errors
                        .Select(e => new
                        {
                            field = e.PropertyName,
                            error = e.ErrorMessage
                        });
                    break;

                case KeyNotFoundException:
                    statusCode = StatusCodes.Status404NotFound;
                    message = ex.Message;
                    break;

                case ArgumentException:
                    statusCode = StatusCodes.Status400BadRequest;
                    message = ex.Message;
                    break;

                case UnauthorizedAccessException:
                    statusCode = StatusCodes.Status401Unauthorized;
                    message = "Unauthorized";
                    break;

                case DbUpdateException:
                    statusCode = StatusCodes.Status500InternalServerError;
                    message = "Database error occurred";
                    break;

                case JsonException:
                    statusCode = StatusCodes.Status400BadRequest;
                    message = "Invalid JSON format";
                    break;
            }

            var response = new
            {
                statusCode = statusCode,
                message = message,
                errors = errors
            };

            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json";

            await context.Response.WriteAsJsonAsync(response);
        }
    }
}