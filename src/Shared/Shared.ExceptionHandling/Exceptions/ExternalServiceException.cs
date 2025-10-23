namespace Shared.ExceptionHandling.Exceptions;

/// <summary>
/// Exception thrown when external service calls fail
/// </summary>
public class ExternalServiceException : Exception
{
    public string ServiceName { get; }
    public int? StatusCode { get; }
    public string? ResponseContent { get; }

    public ExternalServiceException(string serviceName, string message) 
        : base($"External service '{serviceName}' error: {message}")
    {
        ServiceName = serviceName;
    }

    public ExternalServiceException(string serviceName, string message, int statusCode, string? responseContent = null) 
        : base($"External service '{serviceName}' returned {statusCode}: {message}")
    {
        ServiceName = serviceName;
        StatusCode = statusCode;
        ResponseContent = responseContent;
    }

    public ExternalServiceException(string serviceName, string message, Exception innerException) 
        : base($"External service '{serviceName}' error: {message}", innerException)
    {
        ServiceName = serviceName;
    }
}