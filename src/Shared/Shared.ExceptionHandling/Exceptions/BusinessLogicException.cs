namespace Shared.ExceptionHandling.Exceptions;

/// <summary>
/// Exception thrown when business logic validation fails
/// </summary>
public class BusinessLogicException : Exception
{
    public string ErrorCode { get; }
    public object? Details { get; }

    public BusinessLogicException(string message, string errorCode = "BUSINESS_LOGIC_ERROR") 
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public BusinessLogicException(string message, string errorCode, object? details) 
        : base(message)
    {
        ErrorCode = errorCode;
        Details = details;
    }

    public BusinessLogicException(string message, Exception innerException, string errorCode = "BUSINESS_LOGIC_ERROR") 
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}