using Shared.Messaging.Consumers;
using Shared.Messaging.Configuration;
using Shared.Messaging.Contracts;

namespace InventoryService.Services;

/// <summary>
/// Background service that manages RabbitMQ message consumers
/// </summary>
public class MessageConsumerService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly RabbitMQSettings _rabbitMQSettings;
    private readonly ILogger<MessageConsumerService> _logger;
    private IMessageConsumer? _stockReductionConsumer;

    public MessageConsumerService(
        IServiceProvider serviceProvider,
        RabbitMQSettings rabbitMQSettings,
        ILogger<MessageConsumerService> logger)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _rabbitMQSettings = rabbitMQSettings ?? throw new ArgumentNullException(nameof(rabbitMQSettings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting message consumer service");

        try
        {
            // Start stock reduction consumer
            await StartStockReductionConsumer(stoppingToken);

            // Keep the service running
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
                _logger.LogDebug("Message consumer service is running");
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Message consumer service is stopping due to cancellation");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in message consumer service");
            throw;
        }
    }

    private async Task StartStockReductionConsumer(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            _stockReductionConsumer = scope.ServiceProvider.GetRequiredService<IMessageConsumer>();

            _logger.LogInformation("Starting stock reduction message consumer");
            
            await _stockReductionConsumer.StartConsumingAsync(
                _rabbitMQSettings.StockReductionQueueName, 
                cancellationToken);

            _logger.LogInformation("Stock reduction message consumer started successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start stock reduction message consumer");
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping message consumer service");

        try
        {
            if (_stockReductionConsumer != null)
            {
                await _stockReductionConsumer.StopConsumingAsync();
                _stockReductionConsumer.Dispose();
                _stockReductionConsumer = null;
            }

            await base.StopAsync(cancellationToken);
            _logger.LogInformation("Message consumer service stopped successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error stopping message consumer service");
            throw;
        }
    }

    public override void Dispose()
    {
        try
        {
            _stockReductionConsumer?.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disposing message consumer service");
        }
        finally
        {
            base.Dispose();
        }
    }
}