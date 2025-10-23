using System.Diagnostics;
using System.Text;

namespace ApiGateway.Middleware;

/// <summary>
/// Middleware for logging HTTP requests and responses
/// </summary>
public class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

    public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = Guid.NewGuid().ToString();
        context.Items["CorrelationId"] = correlationId;
        
        // Add correlation ID to response headers
        context.Response.Headers["X-Correlation-ID"] = correlationId;

        var stopwatch = Stopwatch.StartNew();
        
        // Log request
        await LogRequestAsync(context, correlationId);

        // Capture original response body stream
        var originalResponseBodyStream = context.Response.Body;
        
        using var responseBodyStream = new MemoryStream();
        context.Response.Body = responseBodyStream;

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            
            // Log response
            await LogResponseAsync(context, correlationId, stopwatch.ElapsedMilliseconds);
            
            // Copy response back to original stream
            responseBodyStream.Seek(0, SeekOrigin.Begin);
            await responseBodyStream.CopyToAsync(originalResponseBodyStream);
        }
    }

    private async Task LogRequestAsync(HttpContext context, string correlationId)
    {
        var request = context.Request;
        
        var requestLog = new
        {
            CorrelationId = correlationId,
            Method = request.Method,
            Path = request.Path.Value,
            QueryString = request.QueryString.Value,
            Headers = request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString()),
            UserAgent = request.Headers["User-Agent"].ToString(),
            RemoteIpAddress = context.Connection.RemoteIpAddress?.ToString(),
            Timestamp = DateTime.UtcNow
        };

        _logger.LogInformation("Incoming Request: {RequestLog}", System.Text.Json.JsonSerializer.Serialize(requestLog));

        // Log request body for POST/PUT requests (be careful with sensitive data)
        if (request.Method == "POST" || request.Method == "PUT")
        {
            request.EnableBuffering();
            var requestBody = await ReadStreamAsync(request.Body);
            request.Body.Position = 0;
            
            if (!string.IsNullOrEmpty(requestBody) && requestBody.Length < 1000) // Limit body logging
            {
                _logger.LogInformation("Request Body for {CorrelationId}: {RequestBody}", correlationId, requestBody);
            }
        }
    }

    private async Task LogResponseAsync(HttpContext context, string correlationId, long elapsedMilliseconds)
    {
        var response = context.Response;
        
        var responseLog = new
        {
            CorrelationId = correlationId,
            StatusCode = response.StatusCode,
            Headers = response.Headers.ToDictionary(h => h.Key, h => h.Value.ToString()),
            ElapsedMilliseconds = elapsedMilliseconds,
            Timestamp = DateTime.UtcNow
        };

        var logLevel = response.StatusCode >= 400 ? LogLevel.Warning : LogLevel.Information;
        _logger.Log(logLevel, "Outgoing Response: {ResponseLog}", System.Text.Json.JsonSerializer.Serialize(responseLog));

        // Log response body for errors (be careful with sensitive data)
        if (response.StatusCode >= 400)
        {
            response.Body.Seek(0, SeekOrigin.Begin);
            var responseBody = await ReadStreamAsync(response.Body);
            response.Body.Seek(0, SeekOrigin.Begin);
            
            if (!string.IsNullOrEmpty(responseBody) && responseBody.Length < 1000) // Limit body logging
            {
                _logger.LogWarning("Error Response Body for {CorrelationId}: {ResponseBody}", correlationId, responseBody);
            }
        }
    }

    private static async Task<string> ReadStreamAsync(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        return await reader.ReadToEndAsync();
    }
}