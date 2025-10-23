using Xunit;
using Moq;
using Moq.Protected;
using Microsoft.Extensions.Logging;
using SalesService.Services;
using SalesService.DTOs;
using System.Net;
using System.Text.Json;

namespace SalesService.Tests.Services;

public class InventoryServiceTests
{
    private readonly Mock<HttpMessageHandler> _mockHttpMessageHandler;
    private readonly HttpClient _httpClient;
    private readonly Mock<ILogger<InventoryService>> _mockLogger;
    private readonly InventoryService _inventoryService;
    private readonly JsonSerializerOptions _jsonOptions;

    public InventoryServiceTests()
    {
        _mockHttpMessageHandler = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_mockHttpMessageHandler.Object)
        {
            BaseAddress = new Uri("http://localhost:5001")
        };
        _mockLogger = new Mock<ILogger<InventoryService>>();
        _inventoryService = new InventoryService(_httpClient, _mockLogger.Object);
        
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    [Fact]
    public async Task GetProductAsync_ExistingProduct_ReturnsProduct()
    {
        // Arrange
        var product = new ProductDto
        {
            Id = 1,
            Name = "Test Product",
            Description = "Test Description",
            Price = 19.99m,
            StockQuantity = 100
        };

        var json = JsonSerializer.Serialize(product, _jsonOptions);
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json)
        };

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/api/products/1")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        // Act
        var result = await _inventoryService.GetProductAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        Assert.Equal("Test Product", result.Name);
        Assert.Equal(19.99m, result.Price);
        Assert.Equal(100, result.StockQuantity);
    }

    [Fact]
    public async Task GetProductAsync_ProductNotFound_ReturnsNull()
    {
        // Arrange
        var response = new HttpResponseMessage(HttpStatusCode.NotFound);

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/api/products/999")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        // Act
        var result = await _inventoryService.GetProductAsync(999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetProductAsync_HttpRequestException_ThrowsInvalidOperationException()
    {
        // Arrange
        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network error"));

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _inventoryService.GetProductAsync(1));
        
        Assert.Contains("Failed to communicate with inventory service", exception.Message);
        Assert.IsType<HttpRequestException>(exception.InnerException);
    }

    [Fact]
    public async Task GetProductAsync_TaskCanceledException_ThrowsInvalidOperationException()
    {
        // Arrange
        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new TaskCanceledException("Request timeout"));

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _inventoryService.GetProductAsync(1));
        
        Assert.Contains("Timeout while communicating with inventory service", exception.Message);
        Assert.IsType<TaskCanceledException>(exception.InnerException);
    }

    [Fact]
    public async Task ValidateStockAsync_SufficientStock_ReturnsTrue()
    {
        // Arrange
        var product = new ProductDto
        {
            Id = 1,
            Name = "Test Product",
            Price = 19.99m,
            StockQuantity = 100
        };

        SetupProductResponse(1, product);

        // Act
        var result = await _inventoryService.ValidateStockAsync(1, 50);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task ValidateStockAsync_InsufficientStock_ReturnsFalse()
    {
        // Arrange
        var product = new ProductDto
        {
            Id = 1,
            Name = "Test Product",
            Price = 19.99m,
            StockQuantity = 25
        };

        SetupProductResponse(1, product);

        // Act
        var result = await _inventoryService.ValidateStockAsync(1, 50);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ValidateStockAsync_ProductNotFound_ReturnsFalse()
    {
        // Arrange
        var response = new HttpResponseMessage(HttpStatusCode.NotFound);

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/api/products/999")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        // Act
        var result = await _inventoryService.ValidateStockAsync(999, 50);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ValidateMultipleStockAsync_AllAvailable_ReturnsAllAvailable()
    {
        // Arrange
        var product1 = new ProductDto { Id = 1, Name = "Product 1", Price = 10.99m, StockQuantity = 100 };
        var product2 = new ProductDto { Id = 2, Name = "Product 2", Price = 15.99m, StockQuantity = 50 };

        SetupProductResponse(1, product1);
        SetupProductResponse(2, product2);

        var requests = new List<StockValidationRequest>
        {
            new() { ProductId = 1, RequestedQuantity = 10 },
            new() { ProductId = 2, RequestedQuantity = 25 }
        };

        // Act
        var results = await _inventoryService.ValidateMultipleStockAsync(requests);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.All(results, r => Assert.True(r.IsAvailable));
        Assert.Equal("Stock available", results[0].Message);
        Assert.Equal("Stock available", results[1].Message);
        Assert.Equal(100, results[0].AvailableQuantity);
        Assert.Equal(50, results[1].AvailableQuantity);
    }

    [Fact]
    public async Task ValidateMultipleStockAsync_SomeUnavailable_ReturnsCorrectStatus()
    {
        // Arrange
        var product1 = new ProductDto { Id = 1, Name = "Product 1", Price = 10.99m, StockQuantity = 5 };
        var product2 = new ProductDto { Id = 2, Name = "Product 2", Price = 15.99m, StockQuantity = 50 };

        SetupProductResponse(1, product1);
        SetupProductResponse(2, product2);

        var requests = new List<StockValidationRequest>
        {
            new() { ProductId = 1, RequestedQuantity = 10 },
            new() { ProductId = 2, RequestedQuantity = 25 }
        };

        // Act
        var results = await _inventoryService.ValidateMultipleStockAsync(requests);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.False(results[0].IsAvailable);
        Assert.True(results[1].IsAvailable);
        Assert.Contains("Insufficient stock", results[0].Message);
        Assert.Equal("Stock available", results[1].Message);
        Assert.Equal(5, results[0].AvailableQuantity);
        Assert.Equal(50, results[1].AvailableQuantity);
    }

    [Fact]
    public async Task ValidateMultipleStockAsync_ProductNotFound_ReturnsNotFoundMessage()
    {
        // Arrange
        var product1 = new ProductDto { Id = 1, Name = "Product 1", Price = 10.99m, StockQuantity = 100 };
        
        SetupProductResponse(1, product1);
        SetupProductNotFoundResponse(999);

        var requests = new List<StockValidationRequest>
        {
            new() { ProductId = 1, RequestedQuantity = 10 },
            new() { ProductId = 999, RequestedQuantity = 5 }
        };

        // Act
        var results = await _inventoryService.ValidateMultipleStockAsync(requests);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.True(results[0].IsAvailable);
        Assert.False(results[1].IsAvailable);
        Assert.Equal("Stock available", results[0].Message);
        Assert.Equal("Product 999 not found", results[1].Message);
        Assert.Equal(0, results[1].AvailableQuantity);
    }

    [Fact]
    public async Task ValidateMultipleStockAsync_EmptyList_ReturnsEmptyList()
    {
        // Arrange
        var requests = new List<StockValidationRequest>();

        // Act
        var results = await _inventoryService.ValidateMultipleStockAsync(requests);

        // Assert
        Assert.Empty(results);
    }

    private void SetupProductResponse(int productId, ProductDto product)
    {
        var json = JsonSerializer.Serialize(product, _jsonOptions);
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json)
        };

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains($"/api/products/{productId}")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);
    }

    private void SetupProductNotFoundResponse(int productId)
    {
        var response = new HttpResponseMessage(HttpStatusCode.NotFound);

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains($"/api/products/{productId}")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);
    }
}