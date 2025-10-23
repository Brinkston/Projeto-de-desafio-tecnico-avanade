using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Messaging.Configuration;
using Shared.Messaging.Connection;
using Shared.Messaging.Contracts;
using System.Text;

namespace Shared.Messaging.Consumers;

/// <summary>
/// RabbitMQ implementation of message consumer
/// </summary>
/// <typeparam name="T">Type of message to consume</typeparam>
public class RabbitMQMessageConsumer<T> : IMessageConsumer where T : class, IMessage
{
    private readonly IRabbitMQConnectionManager _connectionManager;
    private readonly RabbitMQSettings _settings;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RabbitMQMessageConsumer<T>> _logger;
    private IModel? _channel;
    private string? _consumerTag;
    private bool _disposed = false;

    public RabbitMQMessageConsumer(
        IRabbitMQConnectionManager connectionManager,
        RabbitMQSettings settings,
        IServiceProvider serviceProvider,
        ILogger<RabbitMQMessageConsumer<T>> logger)
    {
        _connectionManager = connectionManager ?? throw new ArgumentNullException(nameof(connectionManager));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task StartConsumingAsync(string queueName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(queueName))
            throw new ArgumentException("Queue name cannot be null or empty", nameof(queueName));

        try
        {
            _channel = _connectionManager.CreateChannel();
            
            // Declare exchange and queue
            _channel.ExchangeDeclare(
                exchange: _settings.ExchangeName,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false);

            _channel.QueueDeclare(
                queue: queueName,
                durable: true,
                exclusive: false,
                autoDelete: false);

            // Bind queue to exchange (for stock reduction events)
            if (queueName == _settings.StockReductionQueueName)
            {
                _channel.QueueBind(
                    queue: queueName,
                    exchange: _settings.ExchangeName,
                    routingKey: _settings.StockReductionRoutingKey);
            }

            // Set up consumer
            var consumer = new EventingBasicConsumer(_channel);
            consumer.Received += async (model, ea) =>
            {
                await HandleMessage(ea, cancellationToken);
            };

            _consumerTag = _channel.BasicConsume(
                queue: queueName,
                autoAck: false,
                consumer: consumer);

            _logger.LogInformation("Started consuming messages from queue: {QueueName}", queueName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start consuming messages from queue: {QueueName}", queueName);
            throw;
        }
    }

    public async Task StopConsumingAsync()
    {
        try
        {
            if (_channel?.IsOpen == true && !string.IsNullOrEmpty(_consumerTag))
            {
                _channel.BasicCancel(_consumerTag);
                _consumerTag = null;
            }

            _logger.LogInformation("Stopped consuming messages");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error stopping message consumer");
        }
    }

    private async Task HandleMessage(BasicDeliverEventArgs ea, CancellationToken cancellationToken)
    {
        var messageId = ea.BasicProperties?.MessageId ?? "unknown";
        
        try
        {
            var body = ea.Body.ToArray();
            var messageJson = Encoding.UTF8.GetString(body);
            
            _logger.LogDebug("Received message: {MessageId}", messageId);

            // Deserialize message
            var message = JsonConvert.DeserializeObject<T>(messageJson);
            if (message == null)
            {
                _logger.LogError("Failed to deserialize message: {MessageId}", messageId);
                _channel?.BasicNack(ea.DeliveryTag, false, false);
                return;
            }

            // Get message handler from DI container
            using var scope = _serviceProvider.CreateScope();
            var handler = scope.ServiceProvider.GetService<IMessageHandler<T>>();
            
            if (handler == null)
            {
                _logger.LogError("No handler found for message type: {MessageType}", typeof(T).Name);
                _channel?.BasicNack(ea.DeliveryTag, false, false);
                return;
            }

            // Handle message
            await handler.HandleAsync(message, cancellationToken);

            // Acknowledge message
            _channel?.BasicAck(ea.DeliveryTag, false);
            
            _logger.LogDebug("Successfully processed message: {MessageId}", messageId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing message: {MessageId}", messageId);
            
            // Check retry count and either retry or send to dead letter queue
            var retryCount = GetRetryCount(ea.BasicProperties);
            if (retryCount < _settings.MaxRetryAttempts)
            {
                _logger.LogInformation("Retrying message: {MessageId}, Attempt: {RetryCount}", messageId, retryCount + 1);
                
                // Reject and requeue for retry
                _channel?.BasicNack(ea.DeliveryTag, false, true);
            }
            else
            {
                _logger.LogError("Max retry attempts reached for message: {MessageId}", messageId);
                
                // Send to dead letter queue
                _channel?.BasicNack(ea.DeliveryTag, false, false);
            }
        }
    }

    private int GetRetryCount(IBasicProperties? properties)
    {
        if (properties?.Headers != null && 
            properties.Headers.TryGetValue("x-retry-count", out var retryCountObj) &&
            retryCountObj is byte[] retryCountBytes)
        {
            return BitConverter.ToInt32(retryCountBytes, 0);
        }
        return 0;
    }

    public void Dispose()
    {
        if (_disposed) return;

        _disposed = true;

        try
        {
            StopConsumingAsync().GetAwaiter().GetResult();
            _channel?.Close();
            _channel?.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disposing message consumer");
        }
    }
}