//using Serilog;
//using SerilogConfig.Exceptions;
//using System.ComponentModel.DataAnnotations;
//using System.Net;
//using System.Net.Sockets;
//using System.Reflection;
//using System.Security.Authentication;
//using System.Text;
//using System.Text.Json;

//namespace ClientAdmin.Api.Extensions
//{
//    public class ErrorHandlerMiddleware(RequestDelegate next)
//    {
//        //private static readonly object _lock = new();
//        private readonly RequestDelegate _next = next;
//        private static bool _logFolderChecked = false;
//        private static readonly string _logDirectory = Path.Combine(AppContext.BaseDirectory, "Logs");
//        private const int _logRetentionDays = 15;

//        public async Task Invoke(HttpContext context)
//        {
//            string requestBody = string.Empty;

//            // Enable buffering to allow multiple reads
//            context.Request.EnableBuffering();

//            // Read the request body and store it
//            if (context.Request.ContentLength > 0)
//            {
//                using (var reader = new StreamReader(
//                    context.Request.Body,
//                    Encoding.UTF8,
//                    detectEncodingFromByteOrderMarks: false,
//                    bufferSize: 1024,
//                    leaveOpen: true))
//                {
//                    requestBody = await reader.ReadToEndAsync();
//                    context.Request.Body.Position = 0; // reset position for downstream middleware
//                }
//            }

//            try
//            {
//                await _next(context); // call next middleware
//            }
//            catch (Exception ex)
//            {
//                EnsureLogDirectoryAndCleanup();

//                // No need to read requestBody again; we already cached it

//                await HandleExceptionAsync(context, requestBody, ex);
//            }
//        }


//        private static void EnsureLogDirectoryAndCleanup()
//        {
//            if (_logFolderChecked) return;

//            // Create folder if not exists
//            if (!Directory.Exists(_logDirectory))
//                Directory.CreateDirectory(_logDirectory);

//            // Delete files older than 15 days
//            var files = Directory.GetFiles(_logDirectory);
//            foreach (var file in files)
//            {
//                var creationTime = File.GetCreationTime(file);
//                if (creationTime < DateTime.Now.AddDays(-_logRetentionDays))
//                {
//                    try
//                    {
//                        File.Delete(file);
//                    }
//                    catch
//                    {
//                    }
//                }
//            }

//            _logFolderChecked = true;
//        }

//        private static async Task HandleExceptionAsync(HttpContext context, string requestBody, Exception exception)
//        {
//            var response = context.Response;
//            response.ContentType = "application/json";

//            // Map HttpStatusCode + User-Friendly Message
//            var (status, friendlyMessage) = exception switch
//            {

//                // 400 — Bad Request
//                ArgumentNullException => (HttpStatusCode.BadRequest, "A required value is missing."),
//                ArgumentOutOfRangeException => (HttpStatusCode.BadRequest, "A value is out of allowed range."),

//                // More general LAST
//                ArgumentException => (HttpStatusCode.BadRequest, "Invalid argument."),
//                FormatException => (HttpStatusCode.BadRequest, "Invalid input format."),
//                ValidationException => (HttpStatusCode.BadRequest, "Validation failed."),

//                // 401 — Unauthorized
//                UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "Unauthorized access."),
//                AuthenticationException => (HttpStatusCode.Unauthorized, "Authentication failed."),

//                // 403 — Forbidden
//                InvalidDataException => (HttpStatusCode.Forbidden, "Access to this data is forbidden."),

//                // 404 — Not Found
//                KeyNotFoundException => (HttpStatusCode.NotFound, "Resource not found."),
//                FileNotFoundException => (HttpStatusCode.NotFound, "File not found."),

//                // 405 — Method Not Allowed
//                NotSupportedException => (HttpStatusCode.MethodNotAllowed, "Operation not supported."),

//                // 409 — Conflict
//                InvalidOperationException => (HttpStatusCode.Conflict, "Invalid operation for current state."),

//                // 422 — Unprocessable Entity
//                JsonException => ((HttpStatusCode)422, "Invalid JSON payload."),
//                AppException => ((HttpStatusCode)422, "Unable to process request."),

//                // 500 — Internal Server Error
//                NullReferenceException => (HttpStatusCode.InternalServerError, "A null reference occurred."),
//                IndexOutOfRangeException => (HttpStatusCode.InternalServerError, "Index out of range."),
//                OverflowException => (HttpStatusCode.InternalServerError, "Numeric overflow."),
//                InvalidProgramException => (HttpStatusCode.InternalServerError, "Runtime program error."),
//                TargetInvocationException => (HttpStatusCode.InternalServerError, "Reflection invocation error."),
//                //OperationCanceledException => (HttpStatusCode.InternalServerError, "Operation canceled."),

//                // 501
//                NotImplementedException => (HttpStatusCode.NotImplemented, "Feature not implemented."),

//                // 502
//                HttpRequestException => (HttpStatusCode.BadGateway, "External service communication failure."),

//                // 503
//                SocketException => (HttpStatusCode.ServiceUnavailable, "Network failure."),
//                TimeoutException => (HttpStatusCode.ServiceUnavailable, "Operation timed out."),

//                // 504
//                TaskCanceledException => (HttpStatusCode.GatewayTimeout, "Request timeout or cancellation."),
//                OperationCanceledException => (HttpStatusCode.InternalServerError, "Operation was cancelled."),

//                // Default
//                _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred.")
//            };

//            response.StatusCode = (int)status;
//            context.Request.EnableBuffering();
//            var crul = GenerateCurl(context, requestBody);

//            // requestBody now contains the actual JSON/body text

//            // Full logging (with stack trace, inner exceptions, request context)
//            var logContext = new
//            {
//                context.Request.Method,
//                context.Request.Path,
//                Query = context.Request.QueryString.ToString(),
//                Headers = context.Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString()),
//                Body = requestBody,
//                ExceptionMessage = exception.Message,
//                InnerException = exception.InnerException?.Message,
//                exception.StackTrace,
//                Curl = crul
//            };

//            //Log.ForContext("RequestContext", logContext, destructureObjects: true)
//            //   .Error(exception, "Unhandled exception occurred");
//            Log.ForContext("RequestContext", logContext, destructureObjects: true).Error(exception, "error occured: " + "");
//            Log.Error(@"Unhandled exception occurred Method: {Method} Path: {Path} CURL (copy & paste): {Curl}", context.Request.Method, context.Request.Path, logContext.Curl);
//            // API Response (returns the actual exception message thrown)
//            var result = JsonSerializer.Serialize(new
//            {
//                status = (int)status,
//                message = exception.Message,
//                userFriendlyMessage = friendlyMessage,
//                errorType = exception.GetType().Name
//            });

//            await response.WriteAsync(result);
//        }

//        private static string GenerateCurl(HttpContext context, string requestBody)
//        {
//            var request = context.Request;
//            var sb = new StringBuilder();

//            sb.Append($"curl -X {request.Method} ");
//            sb.Append($"\"{request.Scheme}://{request.Host}{request.Path}{request.QueryString}\"");

//            foreach (var header in request.Headers)
//            {
//                if (header.Key.Equals("Host", StringComparison.OrdinalIgnoreCase) ||
//                    header.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
//                    continue;

//                sb.Append($" -H \"{header.Key}: {header.Value}\"");
//            }

//            if (!string.IsNullOrWhiteSpace(requestBody))
//            {
//                sb.Append($" -d '{requestBody}'");
//            }

//            return sb.ToString();
//        }

//    }

//}
