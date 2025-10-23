using Xunit;
using Moq;
using Microsoft.Extensions.Logging;
using SalesService.Services;
using SalesService.Repositories;
using SalesService.Models;
using SalesService.DTOs;
using Shared.Messaging.Publishers;
using Shared.Messaging.Contracts;

namespace SalesService.Tests.Services;

public class OrderServiceTests
{
    private readonly Mock<IOrderRepository> _mockOrderRepository;
    private readonly Mock<IInventoryService> _mockInventoryService;
    private readonly Mock<IMessagePublisher> _mockMessagePublisher;
    private readonly Mock<ILogger<OrderService>> _mockLogger;
    private readonly OrderService _orderService;

    public OrderServiceTests()
    {
        _mockOrderRepository = new Mock<IOrderRepository>();
        _mockInventoryService = new Mock<IInventoryService>();
        _mockMessagePublisher = new Mock<IMessagePublisher>();
        _mockLogger = new Mock<ILogger<OrderService>>();
        
        _orderService = new OrderService(
            _mockOrderRepository.Object,
            _mockInventoryService.Object,
            _mockMessagePublisher.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task GetOrderByIdAsync_ExistingOrder_ReturnsOrderDto()
    {
        // Arrange
        var order = CreateTestOrder();
        _mockOrderRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(order);

        // Act
        var result = await _orderService.GetOrderByIdAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        Assert.Equal("customer123", result.CustomerId);
        Assert.Equal(OrderStatus.Pending, result.Status);
        Assert.Equal(29.98m, result.TotalAmount);
        Assert.Equal(2, result.Items.Count);
        _mockOrderRepository.Verify(r => r.GetByIdAsync(1), Times.Once);
    }

    [Fact]
    public async Task GetOrderByIdAsync_NonExistingOrder_ReturnsNull()
    {
        // Arrange
        _mockOrderRepository.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Order?)null);

        // Act
        var result = await _orderService.GetOrderByIdAsync(999);

        // Assert
        Assert.Null(result);
        _mockOrderRepository.Verify(r => r.GetByIdAsync(999), Times.Once);
    }

    [Fact]
    public async Task GetOrdersByCustomerIdAsync_ReturnsCustomerOrders()
    {
        // Arrange
        var orders = new List<Order> { CreateTestOrder(), CreateTestOrder(2, "customer123") };
        _mockOrderRepository.Setup(r => r.GetByCustomerIdAsync("customer123")).ReturnsAsync(orders);

        // Act
        var result = await _orderService.GetOrdersByCustomerIdAsync("customer123");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.All(result, order => Assert.Equal("customer123", order.CustomerId));
        _mockOrderRepository.Verify(r => r.GetByCustomerIdAsync("customer123"), Times.Once);
    }

    [Fact]
    public async Task CreateOrderAsync_ValidOrder_ReturnsCreatedOrder()
    {
        // Arrange
        var request = CreateValidOrderRequest();
        var product1 = new ProductDto { Id = 1, Name = "Product 1", Price = 10.99m, StockQuantity = 100 };
        var product2 = new ProductDto { Id = 2, Name = "Product 2", Price = 18.99m, StockQuantity = 50 };
        
        var stockValidations = new List<StockValidationResponse>
        {
            new() { IsAvailable = true, AvailableQuantity = 100, Message = "Stock available" },
            new() { IsAvailable = true, AvailableQuantity = 50, Message = "Stock available" }
        };

        var createdOrder = CreateTestOrder();

        _mockInventoryService.Setup(s => s.ValidateMultipleStockAsync(It.IsAny<List<StockValidationRequest>>()))
            .ReturnsAsync(stockValidations);
        _mockInventoryService.Setup(s => s.GetProductAsync(1)).ReturnsAsync(product1);
        _mockInventoryService.Setup(s => s.GetProductAsync(2)).ReturnsAsync(product2);
        _mockOrderRepository.Setup(r => r.CreateAsync(It.IsAny<Order>())).ReturnsAsync(createdOrder);
        _mockMessagePublisher.Setup(p => p.PublishStockReductionEventAsync(It.IsAny<StockReductionEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _orderService.CreateOrderAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("customer123", result.CustomerId);
        Assert.Equal(OrderStatus.Pending, result.Status);
        Assert.Equal(29.98m, result.TotalAmount);
        Assert.Equal(2, result.Items.Count);
        
        _mockInventoryService.Verify(s => s.ValidateMultipleStockAsync(It.IsAny<List<StockValidationRequest>>()), Times.Once);
        _mockInventoryService.Verify(s => s.GetProductAsync(1), Times.Once);
        _mockInventoryService.Verify(s => s.GetProductAsync(2), Times.Once);
        _mockOrderRepository.Verify(r => r.CreateAsync(It.IsAny<Order>()), Times.Once);
        _mockMessagePublisher.Verify(p => p.PublishStockReductionEventAsync(It.IsAny<StockReductionEvent>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task CreateOrderAsync_InsufficientStock_ThrowsInvalidOperationException()
    {
        // Arrange
        var request = CreateValidOrderRequest();
        var stockValidations = new List<StockValidationResponse>
        {
            new() { IsAvailable = false, AvailableQuantity = 5, Message = "Insufficient stock. Available: 5, Requested: 10" },
            new() { IsAvailable = true, AvailableQuantity = 50, Message = "Stock available" }
        };

        _mockInventoryService.Setup(s => s.ValidateMultipleStockAsync(It.IsAny<List<StockValidationRequest>>()))
            .ReturnsAsync(stockValidations);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.CreateOrderAsync(request));
        
        Assert.Contains("Insufficient stock", exception.Message);
        _mockInventoryService.Verify(s => s.ValidateMultipleStockAsync(It.IsAny<List<StockValidationRequest>>()), Times.Once);
        _mockOrderRepository.Verify(r => r.CreateAsync(It.IsAny<Order>()), Times.Never);
        _mockMessagePublisher.Verify(p => p.PublishStockReductionEventAsync(It.IsAny<StockReductionEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateOrderAsync_ProductNotFound_ThrowsInvalidOperationException()
    {
        // Arrange
        var request = CreateValidOrderRequest();
        var stockValidations = new List<StockValidationResponse>
        {
            new() { IsAvailable = true, AvailableQuantity = 100, Message = "Stock available" },
            new() { IsAvailable = true, AvailableQuantity = 50, Message = "Stock available" }
        };

        _mockInventoryService.Setup(s => s.ValidateMultipleStockAsync(It.IsAny<List<StockValidationRequest>>()))
            .ReturnsAsync(stockValidations);
        _mockInventoryService.Setup(s => s.GetProductAsync(1)).ReturnsAsync((ProductDto?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.CreateOrderAsync(request));
        
        Assert.Contains("Product 1 not found", exception.Message);
        _mockInventoryService.Verify(s => s.GetProductAsync(1), Times.Once);
        _mockOrderRepository.Verify(r => r.CreateAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_ValidTransition_ReturnsUpdatedOrder()
    {
        // Arrange
        var order = CreateTestOrder();
        var updatedOrder = CreateTestOrder();
        updatedOrder.Status = OrderStatus.Confirmed;

        _mockOrderRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(order);
        _mockOrderRepository.Setup(r => r.UpdateAsync(It.IsAny<Order>())).ReturnsAsync(updatedOrder);

        // Act
        var result = await _orderService.UpdateOrderStatusAsync(1, OrderStatus.Confirmed);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(OrderStatus.Confirmed, result.Status);
        _mockOrderRepository.Verify(r => r.GetByIdAsync(1), Times.Once);
        _mockOrderRepository.Verify(r => r.UpdateAsync(It.IsAny<Order>()), Times.Once);
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_InvalidTransition_ThrowsInvalidOperationException()
    {
        // Arrange
        var order = CreateTestOrder();
        order.Status = OrderStatus.Delivered;

        _mockOrderRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(order);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.UpdateOrderStatusAsync(1, OrderStatus.Pending));
        
        Assert.Contains("Invalid status transition", exception.Message);
        _mockOrderRepository.Verify(r => r.GetByIdAsync(1), Times.Once);
        _mockOrderRepository.Verify(r => r.UpdateAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_OrderNotFound_ThrowsInvalidOperationException()
    {
        // Arrange
        _mockOrderRepository.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Order?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.UpdateOrderStatusAsync(999, OrderStatus.Confirmed));
        
        Assert.Contains("Order 999 not found", exception.Message);
        _mockOrderRepository.Verify(r => r.GetByIdAsync(999), Times.Once);
    }

    [Fact]
    public async Task DeleteOrderAsync_PendingOrder_ReturnsTrue()
    {
        // Arrange
        var order = CreateTestOrder();
        order.Status = OrderStatus.Pending;

        _mockOrderRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(order);
        _mockOrderRepository.Setup(r => r.DeleteAsync(1)).ReturnsAsync(true);

        // Act
        var result = await _orderService.DeleteOrderAsync(1);

        // Assert
        Assert.True(result);
        _mockOrderRepository.Verify(r => r.GetByIdAsync(1), Times.Once);
        _mockOrderRepository.Verify(r => r.DeleteAsync(1), Times.Once);
    }

    [Fact]
    public async Task DeleteOrderAsync_ProcessingOrder_ThrowsInvalidOperationException()
    {
        // Arrange
        var order = CreateTestOrder();
        order.Status = OrderStatus.Processing;

        _mockOrderRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(order);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _orderService.DeleteOrderAsync(1));
        
        Assert.Contains("Cannot delete order 1 with status Processing", exception.Message);
        _mockOrderRepository.Verify(r => r.GetByIdAsync(1), Times.Once);
        _mockOrderRepository.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }

    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Confirmed, true)]
    [InlineData(OrderStatus.Pending, OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Processing, true)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.Processing, OrderStatus.Shipped, true)]
    [InlineData(OrderStatus.Processing, OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Delivered, true)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Pending, false)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Pending, false)]
    [InlineData(OrderStatus.Pending, OrderStatus.Shipped, false)]
    public async Task UpdateOrderStatusAsync_StatusTransitions_ValidatesCorrectly(
        OrderStatus currentStatus, OrderStatus newStatus, bool shouldSucceed)
    {
        // Arrange
        var order = CreateTestOrder();
        order.Status = currentStatus;
        var updatedOrder = CreateTestOrder();
        updatedOrder.Status = newStatus;

        _mockOrderRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(order);
        _mockOrderRepository.Setup(r => r.UpdateAsync(It.IsAny<Order>())).ReturnsAsync(updatedOrder);

        // Act & Assert
        if (shouldSucceed)
        {
            var result = await _orderService.UpdateOrderStatusAsync(1, newStatus);
            Assert.NotNull(result);
            Assert.Equal(newStatus, result.Status);
            _mockOrderRepository.Verify(r => r.UpdateAsync(It.IsAny<Order>()), Times.Once);
        }
        else
        {
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _orderService.UpdateOrderStatusAsync(1, newStatus));
            _mockOrderRepository.Verify(r => r.UpdateAsync(It.IsAny<Order>()), Times.Never);
        }
    }

    private static Order CreateTestOrder(int id = 1, string customerId = "customer123")
    {
        return new Order
        {
            Id = id,
            CustomerId = customerId,
            OrderDate = DateTime.UtcNow,
            Status = OrderStatus.Pending,
            TotalAmount = 29.98m,
            Items = new List<OrderItem>
            {
                new() { Id = 1, OrderId = id, ProductId = 1, Quantity = 1, UnitPrice = 10.99m },
                new() { Id = 2, OrderId = id, ProductId = 2, Quantity = 1, UnitPrice = 18.99m }
            }
        };
    }

    private static CreateOrderRequest CreateValidOrderRequest()
    {
        return new CreateOrderRequest
        {
            CustomerId = "customer123",
            Items = new List<CreateOrderItemRequest>
            {
                new() { ProductId = 1, Quantity = 1 },
                new() { ProductId = 2, Quantity = 1 }
            }
        };
    }
}