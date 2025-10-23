using Shared.Messaging.Contracts;

namespace Shared.Messaging.Publishers;

/// <summary>
/// Interface for publishing messages to RabbitMQ
/// </summary>
public interface IMessagePublisher
{
    /// <summary>
    /// Publishes a message to the specified exchange and routing key
    /// </summary>
    /// <typeparam name="T">Type of message to publish</typeparam>
    /// <param name="message">Message to publish</param>
    /// <param name="exchangeName">Exchange name</param>
    /// <param name="routingKey">Routing key</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Task representing the async operation</returns>
    Task PublishAsync<T>(T message, string exchangeName, string routingKey, CancellationToken cancellationToken = default) 
        where T : class, IMessage;

    /// <summary>
    /// Publishes a stock reduction event
    /// </summary>
    /// <param name="stockReductionEvent">Stock reduction event to publish</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Task representing the async operation</returns>
    Task PublishStockReductionEventAsync(StockReductionEvent stockReductionEvent, CancellationToken cancellationToken = default);
}