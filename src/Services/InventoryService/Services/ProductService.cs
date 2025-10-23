using InventoryService.Repositories;
using Shared.Models.Entities;
using Shared.Models.DTOs;
using Shared.ExceptionHandling.Exceptions;

namespace InventoryService.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly ILogger<ProductService> _logger;

    public ProductService(IProductRepository productRepository, ILogger<ProductService> logger)
    {
        _productRepository = productRepository;
        _logger = logger;
    }

    public async Task<IEnumerable<ProductDto>> GetAllProductsAsync()
    {
        try
        {
            var products = await _productRepository.GetAllAsync();
            return products.Select(MapToDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all products");
            throw;
        }
    }

    public async Task<ProductDto?> GetProductByIdAsync(int id)
    {
        try
        {
            if (id <= 0)
            {
                throw new ValidationException("productId", "Product ID must be greater than zero");
            }

            var product = await _productRepository.GetByIdAsync(id);
            return product != null ? MapToDto(product) : null;
        }
        catch (ValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving product with ID {ProductId}", id);
            throw;
        }
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto createProductDto)
    {
        try
        {
            var product = new Product
            {
                Name = createProductDto.Name,
                Description = createProductDto.Description,
                Price = createProductDto.Price,
                StockQuantity = createProductDto.StockQuantity
            };

            var createdProduct = await _productRepository.CreateAsync(product);
            _logger.LogInformation("Created product {ProductName} with ID {ProductId}", 
                createdProduct.Name, createdProduct.Id);
            
            return MapToDto(createdProduct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating product {ProductName}", createProductDto.Name);
            throw;
        }
    }

    public async Task<ProductDto?> UpdateProductAsync(int id, UpdateProductDto updateProductDto)
    {
        try
        {
            if (id <= 0)
            {
                throw new ValidationException("productId", "Product ID must be greater than zero");
            }

            var existingProduct = await _productRepository.GetByIdAsync(id);
            if (existingProduct == null)
            {
                throw new ResourceNotFoundException("Product", id.ToString());
            }

            // Update only provided fields
            if (!string.IsNullOrEmpty(updateProductDto.Name))
            {
                existingProduct.Name = updateProductDto.Name;
            }

            if (updateProductDto.Description != null)
            {
                existingProduct.Description = updateProductDto.Description;
            }

            if (updateProductDto.Price.HasValue)
            {
                existingProduct.Price = updateProductDto.Price.Value;
            }

            var updatedProduct = await _productRepository.UpdateAsync(existingProduct);
            _logger.LogInformation("Updated product with ID {ProductId}", id);
            
            return MapToDto(updatedProduct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating product with ID {ProductId}", id);
            throw;
        }
    }

    public async Task<bool> DeleteProductAsync(int id)
    {
        try
        {
            var result = await _productRepository.DeleteAsync(id);
            if (result)
            {
                _logger.LogInformation("Deleted product with ID {ProductId}", id);
            }
            else
            {
                _logger.LogWarning("Product with ID {ProductId} not found for deletion", id);
            }
            return result;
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
            if (productId <= 0)
            {
                throw new ValidationException("productId", "Product ID must be greater than zero");
            }

            if (newStockQuantity < 0)
            {
                throw new BusinessLogicException("Stock quantity cannot be negative", "INVALID_STOCK_QUANTITY");
            }

            var result = await _productRepository.UpdateStockAsync(productId, newStockQuantity);
            if (result)
            {
                _logger.LogInformation("Updated stock for product {ProductId} to {StockQuantity}", 
                    productId, newStockQuantity);
            }
            return result;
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
            if (productId <= 0)
            {
                throw new ValidationException("productId", "Product ID must be greater than zero");
            }

            if (quantity <= 0)
            {
                throw new BusinessLogicException("Quantity must be greater than zero", "INVALID_QUANTITY");
            }

            var result = await _productRepository.ReduceStockAsync(productId, quantity);
            if (result)
            {
                _logger.LogInformation("Reduced stock for product {ProductId} by {Quantity}", 
                    productId, quantity);
            }
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reducing stock for product {ProductId}", productId);
            throw;
        }
    }

    public async Task<bool> ValidateStockAvailabilityAsync(int productId, int requiredQuantity)
    {
        try
        {
            if (requiredQuantity <= 0)
            {
                _logger.LogWarning("Invalid required quantity {RequiredQuantity} for stock validation", 
                    requiredQuantity);
                return false;
            }

            var product = await _productRepository.GetByIdAsync(productId);
            if (product == null)
            {
                _logger.LogWarning("Product with ID {ProductId} not found for stock validation", productId);
                return false;
            }

            var isAvailable = product.StockQuantity >= requiredQuantity;
            _logger.LogDebug("Stock validation for product {ProductId}: Available={Available}, Required={Required}, Valid={Valid}", 
                productId, product.StockQuantity, requiredQuantity, isAvailable);
            
            return isAvailable;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating stock availability for product {ProductId}", productId);
            throw;
        }
    }

    private static ProductDto MapToDto(Product product)
    {
        return new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity
        };
    }
}