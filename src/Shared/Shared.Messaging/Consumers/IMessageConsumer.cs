using Shared.Messaging.Contracts;

namespace Shared.Messaging.Consumers;

/// <summary>
/// Interface for consuming messages from RabbitMQ
/// </summary>
public interface IMessageConsumer : IDisposable
{
    /// <summary>
    /// Starts consuming messages from the specified queue
    /// </summary>
    /// <param name="queueName">Name of the queue to consume from</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Task representing the async operation</returns>
    Task StartConsumingAsync(string queueName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops consuming messages
    /// </summary>
    /// <returns>Task representing the async operation</returns>
    Task StopConsumingAsync();
}

/// <summary>
/// Generic interface for message handlers
/// </summary>
/// <typeparam name="T">Type of message to handle</typeparam>
public interface IMessageHandler<T> where T : class, IMessage
{
    /// <summary>
    /// Handles the received message
    /// </summary>
    /// <param name="message">Message to handle</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Task representing the async operation</returns>
    Task HandleAsync(T message, CancellationToken cancellationToken = default);
}