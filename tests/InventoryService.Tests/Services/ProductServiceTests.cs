using Xunit;
using Moq;
using Microsoft.Extensions.Logging;
using InventoryService.Services;
using InventoryService.Repositories;
using Shared.Models.Entities;
using Shared.Models.DTOs;

namespace InventoryService.Tests.Services;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _mockRepository;
    private readonly Mock<ILogger<ProductService>> _mockLogger;
    private readonly ProductService _productService;

    public ProductServiceTests()
    {
        _mockRepository = new Mock<IProductRepository>();
        _mockLogger = new Mock<ILogger<ProductService>>();
        _productService = new ProductService(_mockRepository.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task GetAllProductsAsync_ReturnsAllProducts()
    {
        // Arrange
        var products = new List<Product>
        {
            new Product { Id = 1, Name = "Product 1", Description = "Description 1", Price = 10.99m, StockQuantity = 100 },
            new Product { Id = 2, Name = "Product 2", Description = "Description 2", Price = 20.99m, StockQuantity = 50 }
        };
        _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(products);

        // Act
        var result = await _productService.GetAllProductsAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count());
        Assert.Equal("Product 1", result.First().Name);
        _mockRepository.Verify(r => r.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task GetProductByIdAsync_ExistingProduct_ReturnsProduct()
    {
        // Arrange
        var product = new Product { Id = 1, Name = "Test Product", Description = "Test Description", Price = 15.99m, StockQuantity = 75 };
        _mockRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(product);

        // Act
        var result = await _productService.GetProductByIdAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        Assert.Equal("Test Product", result.Name);
        Assert.Equal(15.99m, result.Price);
        Assert.Equal(75, result.StockQuantity);
        _mockRepository.Verify(r => r.GetByIdAsync(1), Times.Once);
    }

    [Fact]
    public async Task GetProductByIdAsync_NonExistingProduct_ReturnsNull()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Product?)null);

        // Act
        var result = await _productService.GetProductByIdAsync(999);

        // Assert
        Assert.Null(result);
        _mockRepository.Verify(r => r.GetByIdAsync(999), Times.Once);
    }

    [Fact]
    public async Task CreateProductAsync_ValidProduct_ReturnsCreatedProduct()
    {
        // Arrange
        var createDto = new CreateProductDto
        {
            Name = "New Product",
            Description = "New Description",
            Price = 25.99m,
            StockQuantity = 200
        };

        var createdProduct = new Product
        {
            Id = 1,
            Name = createDto.Name,
            Description = createDto.Description,
            Price = createDto.Price,
            StockQuantity = createDto.StockQuantity
        };

        _mockRepository.Setup(r => r.CreateAsync(It.IsAny<Product>())).ReturnsAsync(createdProduct);

        // Act
        var result = await _productService.CreateProductAsync(createDto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        Assert.Equal("New Product", result.Name);
        Assert.Equal(25.99m, result.Price);
        Assert.Equal(200, result.StockQuantity);
        _mockRepository.Verify(r => r.CreateAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task UpdateProductAsync_ExistingProduct_ReturnsUpdatedProduct()
    {
        // Arrange
        var existingProduct = new Product { Id = 1, Name = "Old Name", Description = "Old Description", Price = 10.99m, StockQuantity = 100 };
        var updateDto = new UpdateProductDto { Name = "Updated Name", Price = 15.99m };
        var updatedProduct = new Product { Id = 1, Name = "Updated Name", Description = "Old Description", Price = 15.99m, StockQuantity = 100 };

        _mockRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existingProduct);
        _mockRepository.Setup(r => r.UpdateAsync(It.IsAny<Product>())).ReturnsAsync(updatedProduct);

        // Act
        var result = await _productService.UpdateProductAsync(1, updateDto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Updated Name", result.Name);
        Assert.Equal(15.99m, result.Price);
        _mockRepository.Verify(r => r.GetByIdAsync(1), Times.Once);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task UpdateProductAsync_NonExistingProduct_ReturnsNull()
    {
        // Arrange
        var updateDto = new UpdateProductDto { Name = "Updated Name" };
        _mockRepository.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Product?)null);

        // Act
        var result = await _productService.UpdateProductAsync(999, updateDto);

        // Assert
        Assert.Null(result);
        _mockRepository.Verify(r => r.GetByIdAsync(999), Times.Once);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task DeleteProductAsync_ExistingProduct_ReturnsTrue()
    {
        // Arrange
        _mockRepository.Setup(r => r.DeleteAsync(1)).ReturnsAsync(true);

        // Act
        var result = await _productService.DeleteProductAsync(1);

        // Assert
        Assert.True(result);
        _mockRepository.Verify(r => r.DeleteAsync(1), Times.Once);
    }

    [Fact]
    public async Task DeleteProductAsync_NonExistingProduct_ReturnsFalse()
    {
        // Arrange
        _mockRepository.Setup(r => r.DeleteAsync(999)).ReturnsAsync(false);

        // Act
        var result = await _productService.DeleteProductAsync(999);

        // Assert
        Assert.False(result);
        _mockRepository.Verify(r => r.DeleteAsync(999), Times.Once);
    }

    [Fact]
    public async Task UpdateStockAsync_ValidQuantity_ReturnsTrue()
    {
        // Arrange
        _mockRepository.Setup(r => r.UpdateStockAsync(1, 150)).ReturnsAsync(true);

        // Act
        var result = await _productService.UpdateStockAsync(1, 150);

        // Assert
        Assert.True(result);
        _mockRepository.Verify(r => r.UpdateStockAsync(1, 150), Times.Once);
    }

    [Fact]
    public async Task UpdateStockAsync_NegativeQuantity_ReturnsFalse()
    {
        // Act
        var result = await _productService.UpdateStockAsync(1, -10);

        // Assert
        Assert.False(result);
        _mockRepository.Verify(r => r.UpdateStockAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task ReduceStockAsync_ValidQuantity_ReturnsTrue()
    {
        // Arrange
        _mockRepository.Setup(r => r.ReduceStockAsync(1, 25)).ReturnsAsync(true);

        // Act
        var result = await _productService.ReduceStockAsync(1, 25);

        // Assert
        Assert.True(result);
        _mockRepository.Verify(r => r.ReduceStockAsync(1, 25), Times.Once);
    }

    [Fact]
    public async Task ReduceStockAsync_InvalidQuantity_ReturnsFalse()
    {
        // Act
        var result = await _productService.ReduceStockAsync(1, 0);

        // Assert
        Assert.False(result);
        _mockRepository.Verify(r => r.ReduceStockAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task ValidateStockAvailabilityAsync_SufficientStock_ReturnsTrue()
    {
        // Arrange
        var product = new Product { Id = 1, Name = "Test Product", StockQuantity = 100 };
        _mockRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(product);

        // Act
        var result = await _productService.ValidateStockAvailabilityAsync(1, 50);

        // Assert
        Assert.True(result);
        _mockRepository.Verify(r => r.GetByIdAsync(1), Times.Once);
    }

    [Fact]
    public async Task ValidateStockAvailabilityAsync_InsufficientStock_ReturnsFalse()
    {
        // Arrange
        var product = new Product { Id = 1, Name = "Test Product", StockQuantity = 25 };
        _mockRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(product);

        // Act
        var result = await _productService.ValidateStockAvailabilityAsync(1, 50);

        // Assert
        Assert.False(result);
        _mockRepository.Verify(r => r.GetByIdAsync(1), Times.Once);
    }

    [Fact]
    public async Task ValidateStockAvailabilityAsync_ProductNotFound_ReturnsFalse()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Product?)null);

        // Act
        var result = await _productService.ValidateStockAvailabilityAsync(999, 50);

        // Assert
        Assert.False(result);
        _mockRepository.Verify(r => r.GetByIdAsync(999), Times.Once);
    }

    [Fact]
    public async Task ValidateStockAvailabilityAsync_InvalidQuantity_ReturnsFalse()
    {
        // Act
        var result = await _productService.ValidateStockAvailabilityAsync(1, 0);

        // Assert
        Assert.False(result);
        _mockRepository.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }
}