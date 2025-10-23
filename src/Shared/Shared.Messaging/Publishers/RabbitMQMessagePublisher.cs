using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using RabbitMQ.Client;
using Shared.Messaging.Configuration;
using Shared.Messaging.Connection;
using Shared.Messaging.Contracts;
using System.Text;

namespace Shared.Messaging.Publishers;

/// <summary>
/// RabbitMQ implementation of message publisher
/// </summary>
public class RabbitMQMessagePublisher : IMessagePublisher
{
    private readonly IRabbitMQConnectionManager _connectionManager;
    private readonly RabbitMQSettings _settings;
    private readonly ILogger<RabbitMQMessagePublisher> _logger;

    public RabbitMQMessagePublisher(
        IRabbitMQConnectionManager connectionManager,
        RabbitMQSettings settings,
        ILogger<RabbitMQMessagePublisher> logger)
    {
        _connectionManager = connectionManager ?? throw new ArgumentNullException(nameof(connectionManager));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task PublishAsync<T>(T message, string exchangeName, string routingKey, CancellationToken cancellationToken = default) 
        where T : class, IMessage
    {
        if (message == null)
            throw new ArgumentNullException(nameof(message));

        if (string.IsNullOrWhiteSpace(exchangeName))
            throw new ArgumentException("Exchange name cannot be null or empty", nameof(exchangeName));

        if (string.IsNullOrWhiteSpace(routingKey))
            throw new ArgumentException("Routing key cannot be null or empty", nameof(routingKey));

        try
        {
            using var channel = _connectionManager.CreateChannel();
            
            // Declare exchange
            channel.ExchangeDeclare(
                exchange: exchangeName,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false);

            // Serialize message
            var messageBody = JsonConvert.SerializeObject(message, new JsonSerializerSettings
            {
                DateFormatHandling = DateFormatHandling.IsoDateFormat,
                DateTimeZoneHandling = DateTimeZoneHandling.Utc
            });
            
            var body = Encoding.UTF8.GetBytes(messageBody);

            // Set message properties
            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.MessageId = message.MessageId;
            properties.Timestamp = new AmqpTimestamp(((DateTimeOffset)message.Timestamp).ToUnixTimeSeconds());
            properties.Type = typeof(T).Name;
            
            if (!string.IsNullOrWhiteSpace(message.CorrelationId))
            {
                properties.CorrelationId = message.CorrelationId;
            }

            // Publish message
            channel.BasicPublish(
                exchange: exchangeName,
                routingKey: routingKey,
                basicProperties: properties,
                body: body);

            // Wait for confirmation
            channel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(5));

            _logger.LogInformation(
                "Message published successfully. MessageId: {MessageId}, Exchange: {Exchange}, RoutingKey: {RoutingKey}",
                message.MessageId, exchangeName, routingKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Failed to publish message. MessageId: {MessageId}, Exchange: {Exchange}, RoutingKey: {RoutingKey}",
                message.MessageId, exchangeName, routingKey);
            throw;
        }
    }

    public async Task PublishStockReductionEventAsync(StockReductionEvent stockReductionEvent, CancellationToken cancellationToken = default)
    {
        await PublishAsync(
            stockReductionEvent, 
            _settings.ExchangeName, 
            _settings.StockReductionRoutingKey, 
            cancellationToken);
    }
}