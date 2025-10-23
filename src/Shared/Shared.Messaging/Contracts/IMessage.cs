namespace Shared.Messaging.Contracts;

/// <summary>
/// Base interface for all messages
/// </summary>
public interface IMessage
{
    /// <summary>
    /// Unique identifier for the message
    /// </summary>
    string MessageId { get; set; }
    
    /// <summary>
    /// Timestamp when the message was created
    /// </summary>
    DateTime Timestamp { get; set; }
    
    /// <summary>
    /// Correlation ID for tracking related messages
    /// </summary>
    string? CorrelationId { get; set; }
}