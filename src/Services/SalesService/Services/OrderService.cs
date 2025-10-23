using SalesService.DTOs;
using SalesService.Models;
using SalesService.Repositories;
using Shared.Messaging.Publishers;
using Shared.Messaging.Contracts;
using Shared.ExceptionHandling.Exceptions;

namespace SalesService.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IInventoryService _inventoryService;
    private readonly IMessagePublisher _messagePublisher;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        IOrderRepository orderRepository,
        IInventoryService inventoryService,
        IMessagePublisher messagePublisher,
        ILogger<OrderService> logger)
    {
        _orderRepository = orderRepository;
        _inventoryService = inventoryService;
        _messagePublisher = messagePublisher;
        _logger = logger;
    }

    public async Task<OrderDto?> GetOrderByIdAsync(int id)
    {
        try
        {
            _logger.LogInformation("Retrieving order {OrderId}", id);
            
            var order = await _orderRepository.GetByIdAsync(id);
            
            if (order == null)
            {
                throw new ResourceNotFoundException("Order", id.ToString());
            }
            
            return MapToDto(order);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving order {OrderId}", id);
            throw;
        }
    }

    public async Task<List<OrderDto>> GetOrdersByCustomerIdAsync(string customerId)
    {
        try
        {
            _logger.LogInformation("Retrieving orders for customer {CustomerId}", customerId);
            
            var orders = await _orderRepository.GetByCustomerIdAsync(customerId);
            
            return orders.Select(MapToDto).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving orders for customer {CustomerId}", customerId);
            throw;
        }
    }

    public async Task<List<OrderDto>> GetAllOrdersAsync()
    {
        try
        {
            _logger.LogInformation("Retrieving all orders");
            
            var orders = await _orderRepository.GetAllAsync();
            
            return orders.Select(MapToDto).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all orders");
            throw;
        }
    }

    public async Task<OrderDto> CreateOrderAsync(CreateOrderRequest request)
    {
        try
        {
            _logger.LogInformation("Creating order for customer {CustomerId} with {ItemCount} items", 
                request.CustomerId, request.Items.Count);

            // Validate stock availability for all items
            var stockValidationRequests = request.Items.Select(item => new StockValidationRequest
            {
                ProductId = item.ProductId,
                RequestedQuantity = item.Quantity
            }).ToList();

            var stockValidations = await _inventoryService.ValidateMultipleStockAsync(stockValidationRequests);
            
            var unavailableItems = stockValidations.Where(v => !v.IsAvailable).ToList();
            if (unavailableItems.Any())
            {
                var errorMessage = string.Join("; ", unavailableItems.Select(v => v.Message));
                _logger.LogWarning("Order creation failed due to insufficient stock: {ErrorMessage}", errorMessage);
                throw new BusinessLogicException($"Insufficient stock: {errorMessage}", "INSUFFICIENT_STOCK", unavailableItems);
            }

            // Get product details for pricing
            var orderItems = new List<OrderItem>();
            decimal totalAmount = 0;

            foreach (var item in request.Items)
            {
                var product = await _inventoryService.GetProductAsync(item.ProductId);
                if (product == null)
                {
                    throw new ResourceNotFoundException("Product", item.ProductId.ToString());
                }

                var orderItem = new OrderItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = product.Price
                };

                orderItems.Add(orderItem);
                totalAmount += orderItem.Quantity * orderItem.UnitPrice;
            }

            // Create the order
            var order = new Order
            {
                CustomerId = request.CustomerId,
                OrderDate = DateTime.UtcNow,
                Status = OrderStatus.Pending,
                TotalAmount = totalAmount,
                Items = orderItems
            };

            var createdOrder = await _orderRepository.CreateAsync(order);
            
            _logger.LogInformation("Successfully created order {OrderId} for customer {CustomerId} with total amount {TotalAmount}", 
                createdOrder.Id, request.CustomerId, totalAmount);

            // Publish stock reduction events for each order item
            await PublishStockReductionEventsAsync(createdOrder);

            return MapToDto(createdOrder);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order for customer {CustomerId}", request.CustomerId);
            throw;
        }
    }

    public async Task<OrderDto> UpdateOrderStatusAsync(int id, OrderStatus status)
    {
        try
        {
            _logger.LogInformation("Updating order {OrderId} status to {Status}", id, status);
            
            var order = await _orderRepository.GetByIdAsync(id);
            if (order == null)
            {
                throw new ResourceNotFoundException("Order", id.ToString());
            }

            // Validate status transition
            if (!IsValidStatusTransition(order.Status, status))
            {
                throw new BusinessLogicException($"Invalid status transition from {order.Status} to {status}", "INVALID_STATUS_TRANSITION");
            }

            order.Status = status;
            var updatedOrder = await _orderRepository.UpdateAsync(order);
            
            _logger.LogInformation("Successfully updated order {OrderId} status to {Status}", id, status);
            
            return MapToDto(updatedOrder);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating order {OrderId} status", id);
            throw;
        }
    }

    public async Task<bool> DeleteOrderAsync(int id)
    {
        try
        {
            _logger.LogInformation("Deleting order {OrderId}", id);
            
            var order = await _orderRepository.GetByIdAsync(id);
            if (order == null)
            {
                _logger.LogWarning("Order {OrderId} not found for deletion", id);
                return false;
            }

            // Only allow deletion of pending or cancelled orders
            if (order.Status != OrderStatus.Pending && order.Status != OrderStatus.Cancelled)
            {
                throw new BusinessLogicException($"Cannot delete order {id} with status {order.Status}", "INVALID_ORDER_STATUS_FOR_DELETION");
            }

            var result = await _orderRepository.DeleteAsync(id);
            
            if (result)
            {
                _logger.LogInformation("Successfully deleted order {OrderId}", id);
            }
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting order {OrderId}", id);
            throw;
        }
    }

    private static OrderDto MapToDto(Order order)
    {
        return new OrderDto
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            OrderDate = order.OrderDate,
            Status = order.Status,
            TotalAmount = order.TotalAmount,
            Items = order.Items.Select(item => new OrderItemDto
            {
                Id = item.Id,
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            }).ToList()
        };
    }

    private async Task PublishStockReductionEventsAsync(Order order)
    {
        try
        {
            _logger.LogInformation("Publishing stock reduction events for order {OrderId} with {ItemCount} items", 
                order.Id, order.Items.Count);

            var publishTasks = order.Items.Select(async item =>
            {
                var stockReductionEvent = new StockReductionEvent
                {
                    MessageId = Guid.NewGuid().ToString(),
                    Timestamp = DateTime.UtcNow,
                    CorrelationId = order.Id.ToString(),
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    OrderId = order.Id,
                    CustomerId = order.CustomerId
                };

                await _messagePublisher.PublishStockReductionEventAsync(stockReductionEvent);
                
                _logger.LogInformation("Published stock reduction event for product {ProductId}, quantity {Quantity}, order {OrderId}", 
                    item.ProductId, item.Quantity, order.Id);
            });

            await Task.WhenAll(publishTasks);
            
            _logger.LogInformation("Successfully published all stock reduction events for order {OrderId}", order.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish stock reduction events for order {OrderId}", order.Id);
            // Note: We don't rethrow here to avoid failing the order creation
            // The order is already created, and we can implement retry mechanisms for messaging
        }
    }

    private static bool IsValidStatusTransition(OrderStatus currentStatus, OrderStatus newStatus)
    {
        // Define valid status transitions
        return currentStatus switch
        {
            OrderStatus.Pending => newStatus is OrderStatus.Confirmed or OrderStatus.Cancelled,
            OrderStatus.Confirmed => newStatus is OrderStatus.Processing or OrderStatus.Cancelled,
            OrderStatus.Processing => newStatus is OrderStatus.Shipped or OrderStatus.Cancelled,
            OrderStatus.Shipped => newStatus is OrderStatus.Delivered,
            OrderStatus.Delivered => false, // No transitions from delivered
            OrderStatus.Cancelled => false, // No transitions from cancelled
            _ => false
        };
    }
}