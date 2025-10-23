using Xunit;
using Moq;
using Microsoft.Extensions.Logging;
using InventoryService.MessageHandlers;
using InventoryService.Services;
using Shared.Messaging.Contracts;

namespace InventoryService.Tests.MessageHandlers;

public class StockReductionHandlerTests
{
    private readonly Mock<IProductService> _mockProductService;
    private readonly Mock<ILogger<StockReductionHandler>> _mockLogger;
    private readonly StockReductionHandler _handler;

    public StockReductionHandlerTests()
    {
        _mockProductService = new Mock<IProductService>();
        _mockLogger = new Mock<ILogger<StockReductionHandler>>();
        _handler = new StockReductionHandler(_mockProductService.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task HandleAsync_ValidMessage_ReducesStockSuccessfully()
    {
        // Arrange
        var message = new StockReductionEvent
        {
            MessageId = Guid.NewGuid().ToString(),
            ProductId = 1,
            Quantity = 5,
            OrderId = 100,
            CustomerId = "customer123",
            Timestamp = DateTime.UtcNow
        };

        _mockProductService.Setup(s => s.ReduceStockAsync(1, 5)).ReturnsAsync(true);

        // Act
        await _handler.HandleAsync(message);

        // Assert
        _mockProductService.Verify(s => s.ReduceStockAsync(1, 5), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_StockReductionFails_ThrowsInvalidOperationException()
    {
        // Arrange
        var message = new StockReductionEvent
        {
            MessageId = Guid.NewGuid().ToString(),
            ProductId = 1,
            Quantity = 5,
            OrderId = 100,
            CustomerId = "customer123",
            Timestamp = DateTime.UtcNow
        };

        _mockProductService.Setup(s => s.ReduceStockAsync(1, 5)).ReturnsAsync(false);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _handler.HandleAsync(message));

        Assert.Contains("Failed to reduce stock for ProductId: 1", exception.Message);
        _mockProductService.Verify(s => s.ReduceStockAsync(1, 5), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_NullMessage_ThrowsArgumentNullException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => _handler.HandleAsync(null!));

        _mockProductService.Verify(s => s.ReduceStockAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_InvalidProductId_ThrowsArgumentException()
    {
        // Arrange
        var message = new StockReductionEvent
        {
            MessageId = Guid.NewGuid().ToString(),
            ProductId = 0, // Invalid ProductId
            Quantity = 5,
            OrderId = 100,
            CustomerId = "customer123",
            Timestamp = DateTime.UtcNow
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.HandleAsync(message));

        Assert.Contains("Invalid ProductId: 0", exception.Message);
        _mockProductService.Verify(s => s.ReduceStockAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_InvalidQuantity_ThrowsArgumentException()
    {
        // Arrange
        var message = new StockReductionEvent
        {
            MessageId = Guid.NewGuid().ToString(),
            ProductId = 1,
            Quantity = 0, // Invalid Quantity
            OrderId = 100,
            CustomerId = "customer123",
            Timestamp = DateTime.UtcNow
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.HandleAsync(message));

        Assert.Contains("Invalid Quantity: 0", exception.Message);
        _mockProductService.Verify(s => s.ReduceStockAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_InvalidOrderId_ThrowsArgumentException()
    {
        // Arrange
        var message = new StockReductionEvent
        {
            MessageId = Guid.NewGuid().ToString(),
            ProductId = 1,
            Quantity = 5,
            OrderId = 0, // Invalid OrderId
            CustomerId = "customer123",
            Timestamp = DateTime.UtcNow
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.HandleAsync(message));

        Assert.Contains("Invalid OrderId: 0", exception.Message);
        _mockProductService.Verify(s => s.ReduceStockAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_ProductServiceThrowsException_RethrowsException()
    {
        // Arrange
        var message = new StockReductionEvent
        {
            MessageId = Guid.NewGuid().ToString(),
            ProductId = 1,
            Quantity = 5,
            OrderId = 100,
            CustomerId = "customer123",
            Timestamp = DateTime.UtcNow
        };

        var expectedException = new InvalidOperationException("Database error");
        _mockProductService.Setup(s => s.ReduceStockAsync(1, 5)).ThrowsAsync(expectedException);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _handler.HandleAsync(message));

        Assert.Equal("Database error", exception.Message);
        _mockProductService.Verify(s => s.ReduceStockAsync(1, 5), Times.Once);
    }

    [Fact]
    public void Constructor_NullProductService_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(
            () => new StockReductionHandler(null!, _mockLogger.Object));
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(
            () => new StockReductionHandler(_mockProductService.Object, null!));
    }
}