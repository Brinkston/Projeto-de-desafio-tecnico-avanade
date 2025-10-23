using Microsoft.EntityFrameworkCore;
using InventoryService.Data;
using Shared.Models.Entities;

namespace InventoryService.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly InventoryDbContext _context;
    private readonly ILogger<ProductRepository> _logger;

    public ProductRepository(InventoryDbContext context, ILogger<ProductRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IEnumerable<Product>> GetAllAsync()
    {
        try
        {
            return await _context.Products
                .OrderBy(p => p.Name)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all products");
            throw;
        }
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        try
        {
            return await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving product with ID {ProductId}", id);
            throw;
        }
    }

    public async Task<Product> CreateAsync(Product product)
    {
        try
        {
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            return product;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating product {ProductName}", product.Name);
            throw;
        }
    }

    public async Task<Product> UpdateAsync(Product product)
    {
        try
        {
            _context.Entry(product).State = EntityState.Modified;
            await _context.SaveChangesAsync();
            return product;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating product with ID {ProductId}", product.Id);
            throw;
        }
    }

    public async Task<bool> DeleteAsync(int id)
    {
        try
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return false;
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting product with ID {ProductId}", id);
            throw;
        }
    }

    public async Task<bool> UpdateStockAsync(int productId, int newStockQuantity)
    {
        try
        {
            if (newStockQuantity < 0)
            {
                _logger.LogWarning("Attempted to set negative stock quantity {StockQuantity} for product {ProductId}", 
                    newStockQuantity, productId);
                return false;
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                _logger.LogWarning("Product with ID {ProductId} not found for stock update", productId);
                return false;
            }

            product.StockQuantity = newStockQuantity;
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Updated stock for product {ProductId} to {StockQuantity}", 
                productId, newStockQuantity);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating stock for product {ProductId}", productId);
            throw;
        }
    }

    public async Task<bool> ReduceStockAsync(int productId, int quantity)
    {
        try
        {
            if (quantity <= 0)
            {
                _logger.LogWarning("Invalid quantity {Quantity} for stock reduction of product {ProductId}", 
                    quantity, productId);
                return false;
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                _logger.LogWarning("Product with ID {ProductId} not found for stock reduction", productId);
                return false;
            }

            if (product.StockQuantity < quantity)
            {
                _logger.LogWarning("Insufficient stock for product {ProductId}. Available: {Available}, Requested: {Requested}", 
                    productId, product.StockQuantity, quantity);
                return false;
            }

            product.StockQuantity -= quantity;
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Reduced stock for product {ProductId} by {Quantity}. New stock: {NewStock}", 
                productId, quantity, product.StockQuantity);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reducing stock for product {ProductId}", productId);
            throw;
        }
    }

    public async Task<bool> ExistsAsync(int id)
    {
        try
        {
            return await _context.Products.AnyAsync(p => p.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if product exists with ID {ProductId}", id);
            throw;
        }
    }
}