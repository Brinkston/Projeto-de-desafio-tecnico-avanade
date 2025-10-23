namespace Shared.Messaging.Configuration;

/// <summary>
/// Configuration settings for RabbitMQ connection
/// </summary>
public class RabbitMQSettings
{
    public const string SectionName = "RabbitMQ";
    
    /// <summary>
    /// RabbitMQ connection string (e.g., "amqp://guest:guest@localhost:5672/")
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;
    
    /// <summary>
    /// Name of the exchange for publishing messages
    /// </summary>
    public string ExchangeName { get; set; } = "ecommerce.events";
    
    /// <summary>
    /// Queue name for stock reduction events
    /// </summary>
    public string StockReductionQueueName { get; set; } = "inventory.stock-reduction";
    
    /// <summary>
    /// Routing key for stock reduction events
    /// </summary>
    public string StockReductionRoutingKey { get; set; } = "stock.reduction";
    
    /// <summary>
    /// Maximum number of retry attempts for failed messages
    /// </summary>
    public int MaxRetryAttempts { get; set; } = 3;
    
    /// <summary>
    /// Delay between retry attempts in milliseconds
    /// </summary>
    public int RetryDelayMs { get; set; } = 5000;
    
    /// <summary>
    /// Connection timeout in seconds
    /// </summary>
    public int ConnectionTimeoutSeconds { get; set; } = 30;
}