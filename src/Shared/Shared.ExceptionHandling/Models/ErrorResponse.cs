namespace Shared.ExceptionHandling.Models;

/// <summary>
/// Standardized error response model
/// </summary>
public class ErrorResponse
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public object? Details { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? TraceId { get; set; }
    public string? CorrelationId { get; set; }

    public static ErrorResponse Create(string code, string message, object? details = null, string? traceId = null, string? correlationId = null)
    {
        return new ErrorResponse
        {
            Code = code,
            Message = message,
            Details = details,
            TraceId = traceId,
            CorrelationId = correlationId
        };
    }
}