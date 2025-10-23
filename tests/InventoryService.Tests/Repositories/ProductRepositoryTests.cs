using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using InventoryService.Data;
using InventoryService.Repositories;
using Shared.Models.Entities;

namespace InventoryService.Tests.Repositories;

public class ProductRepositoryTests : IDisposable
{
    private readonly InventoryDbContext _context;
    private readonly Mock<ILogger<ProductRepository>> _mockLogger;
    private readonly ProductRepository _repository;

    public ProductRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new InventoryDbContext(options);
        _mockLogger = new Mock<ILogger<ProductRepository>>();
        _repository = new ProductRepository(_context, _mockLogger.Object);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllProductsOrderedByName()
    {
        // Arrange
        var products = new List<Product>
        {
            new Product { Name = "Zebra Product", Description = "Description", Price = 10.99m, StockQuantity = 100 },
            new Product { Name = "Alpha Product", Description = "Description", Price = 20.99m, StockQuantity = 50 }
        };

        _context.Products.AddRange(products);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetAllAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count());
        Assert.Equal("Alpha Product", result.First().Name);
        Assert.Equal("Zebra Product", result.Last().Name);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingProduct_ReturnsProduct()
    {
        // Arrange
        var product = new Product { Name = "Test Product", Description = "Test Description", Price = 15.99m, StockQuantity = 75 };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(product.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(product.Id, result.Id);
        Assert.Equal("Test Product", result.Name);
        Assert.Equal(15.99m, result.Price);
        Assert.Equal(75, result.StockQuantity);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingProduct_ReturnsNull()
    {
        // Act
        var result = await _repository.GetByIdAsync(999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_ValidProduct_ReturnsCreatedProduct()
    {
        // Arrange
        var product = new Product
        {
            Name = "New Product",
            Description = "New Description",
            Price = 25.99m,
            StockQuantity = 200
        };

        // Act
        var result = await _repository.CreateAsync(product);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Id > 0);
        Assert.Equal("New Product", result.Name);
        Assert.Equal(25.99m, result.Price);
        Assert.Equal(200, result.StockQuantity);

        // Verify it was saved to database
        var savedProduct = await _context.Products.FindAsync(result.Id);
        Assert.NotNull(savedProduct);
        Assert.Equal("New Product", savedProduct.Name);
    }

    [Fact]
    public async Task UpdateAsync_ExistingProduct_ReturnsUpdatedProduct()
    {
        // Arrange
        var product = new Product { Name = "Original Name", Description = "Original Description", Price = 10.99m, StockQuantity = 100 };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Modify the product
        product.Name = "Updated Name";
        product.Price = 15.99m;

        // Act
        var result = await _repository.UpdateAsync(product);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Updated Name", result.Name);
        Assert.Equal(15.99m, result.Price);

        // Verify it was updated in database
        var updatedProduct = await _context.Products.FindAsync(product.Id);
        Assert.NotNull(updatedProduct);
        Assert.Equal("Updated Name", updatedProduct.Name);
        Assert.Equal(15.99m, updatedProduct.Price);
    }

    [Fact]
    public async Task DeleteAsync_ExistingProduct_ReturnsTrue()
    {
        // Arrange
        var product = new Product { Name = "To Delete", Description = "Description", Price = 10.99m, StockQuantity = 100 };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.DeleteAsync(product.Id);

        // Assert
        Assert.True(result);

        // Verify it was deleted from database
        var deletedProduct = await _context.Products.FindAsync(product.Id);
        Assert.Null(deletedProduct);
    }

    [Fact]
    public async Task DeleteAsync_NonExistingProduct_ReturnsFalse()
    {
        // Act
        var result = await _repository.DeleteAsync(999);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task UpdateStockAsync_ValidQuantity_ReturnsTrue()
    {
        // Arrange
        var product = new Product { Name = "Test Product", Description = "Description", Price = 10.99m, StockQuantity = 100 };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.UpdateStockAsync(product.Id, 150);

        // Assert
        Assert.True(result);

        // Verify stock was updated
        var updatedProduct = await _context.Products.FindAsync(product.Id);
        Assert.NotNull(updatedProduct);
        Assert.Equal(150, updatedProduct.StockQuantity);
    }

    [Fact]
    public async Task UpdateStockAsync_NegativeQuantity_ReturnsFalse()
    {
        // Arrange
        var product = new Product { Name = "Test Product", Description = "Description", Price = 10.99m, StockQuantity = 100 };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.UpdateStockAsync(product.Id, -10);

        // Assert
        Assert.False(result);

        // Verify stock was not changed
        var unchangedProduct = await _context.Products.FindAsync(product.Id);
        Assert.NotNull(unchangedProduct);
        Assert.Equal(100, unchangedProduct.StockQuantity);
    }

    [Fact]
    public async Task UpdateStockAsync_NonExistingProduct_ReturnsFalse()
    {
        // Act
        var result = await _repository.UpdateStockAsync(999, 150);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ReduceStockAsync_SufficientStock_ReturnsTrue()
    {
        // Arrange
        var product = new Product { Name = "Test Product", Description = "Description", Price = 10.99m, StockQuantity = 100 };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ReduceStockAsync(product.Id, 25);

        // Assert
        Assert.True(result);

        // Verify stock was reduced
        var updatedProduct = await _context.Products.FindAsync(product.Id);
        Assert.NotNull(updatedProduct);
        Assert.Equal(75, updatedProduct.StockQuantity);
    }

    [Fact]
    public async Task ReduceStockAsync_InsufficientStock_ReturnsFalse()
    {
        // Arrange
        var product = new Product { Name = "Test Product", Description = "Description", Price = 10.99m, StockQuantity = 25 };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ReduceStockAsync(product.Id, 50);

        // Assert
        Assert.False(result);

        // Verify stock was not changed
        var unchangedProduct = await _context.Products.FindAsync(product.Id);
        Assert.NotNull(unchangedProduct);
        Assert.Equal(25, unchangedProduct.StockQuantity);
    }

    [Fact]
    public async Task ReduceStockAsync_InvalidQuantity_ReturnsFalse()
    {
        // Arrange
        var product = new Product { Name = "Test Product", Description = "Description", Price = 10.99m, StockQuantity = 100 };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ReduceStockAsync(product.Id, 0);

        // Assert
        Assert.False(result);

        // Verify stock was not changed
        var unchangedProduct = await _context.Products.FindAsync(product.Id);
        Assert.NotNull(unchangedProduct);
        Assert.Equal(100, unchangedProduct.StockQuantity);
    }

    [Fact]
    public async Task ReduceStockAsync_NonExistingProduct_ReturnsFalse()
    {
        // Act
        var result = await _repository.ReduceStockAsync(999, 25);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ExistsAsync_ExistingProduct_ReturnsTrue()
    {
        // Arrange
        var product = new Product { Name = "Test Product", Description = "Description", Price = 10.99m, StockQuantity = 100 };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsAsync(product.Id);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task ExistsAsync_NonExistingProduct_ReturnsFalse()
    {
        // Act
        var result = await _repository.ExistsAsync(999);

        // Assert
        Assert.False(result);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}