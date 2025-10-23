using Shared.Messaging.Consumers;
using Shared.Messaging.Contracts;
using InventoryService.Services;

namespace InventoryService.MessageHandlers;

/// <summary>
/// Handles stock reduction events from the sales service
/// </summary>
public class StockReductionHandler : IMessageHandler<StockReductionEvent>
{
    private readonly IProductService _productService;
    private readonly ILogger<StockReductionHandler> _logger;

    public StockReductionHandler(IProductService productService, ILogger<StockReductionHandler> logger)
    {
        _productService = productService ?? throw new ArgumentNullException(nameof(productService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task HandleAsync(StockReductionEvent message, CancellationToken cancellationToken = default)
    {
        if (message == null)
        {
            _logger.LogError("Received null stock reduction message");
            throw new ArgumentNullException(nameof(message));
        }

        _logger.LogInformation(
            "Processing stock reduction event - MessageId: {MessageId}, ProductId: {ProductId}, Quantity: {Quantity}, OrderId: {OrderId}, CustomerId: {CustomerId}",
            message.MessageId, message.ProductId, message.Quantity, message.OrderId, message.CustomerId);

        try
        {
            // Validate message data
            if (message.ProductId <= 0)
            {
                _logger.LogError("Invalid ProductId in stock reduction message: {ProductId}", message.ProductId);
                throw new ArgumentException($"Invalid ProductId: {message.ProductId}");
            }

            if (message.Quantity <= 0)
            {
                _logger.LogError("Invalid Quantity in stock reduction message: {Quantity}", message.Quantity);
                throw new ArgumentException($"Invalid Quantity: {message.Quantity}");
            }

            if (message.OrderId <= 0)
            {
                _logger.LogError("Invalid OrderId in stock reduction message: {OrderId}", message.OrderId);
                throw new ArgumentException($"Invalid OrderId: {message.OrderId}");
            }

            // Attempt to reduce stock
            var success = await _productService.ReduceStockAsync(message.ProductId, message.Quantity);

            if (success)
            {
                _logger.LogInformation(
                    "Successfully reduced stock for ProductId: {ProductId} by {Quantity} units for OrderId: {OrderId}",
                    message.ProductId, message.Quantity, message.OrderId);
            }
            else
            {
                _logger.LogError(
                    "Failed to reduce stock for ProductId: {ProductId} by {Quantity} units for OrderId: {OrderId}. Product not found or insufficient stock.",
                    message.ProductId, message.Quantity, message.OrderId);
                
                // This will cause the message to be retried or sent to dead letter queue
                throw new InvalidOperationException(
                    $"Failed to reduce stock for ProductId: {message.ProductId}. Product not found or insufficient stock.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error processing stock reduction event - MessageId: {MessageId}, ProductId: {ProductId}, Quantity: {Quantity}, OrderId: {OrderId}",
                message.MessageId, message.ProductId, message.Quantity, message.OrderId);
            
            // Re-throw to trigger retry mechanism
            throw;
        }
    }
}