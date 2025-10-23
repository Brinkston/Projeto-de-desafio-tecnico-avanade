using Shared.Models.Entities;
using Shared.Models.DTOs;

namespace InventoryService.Services;

public interface IProductService
{
    Task<IEnumerable<ProductDto>> GetAllProductsAsync();
    Task<ProductDto?> GetProductByIdAsync(int id);
    Task<ProductDto> CreateProductAsync(CreateProductDto createProductDto);
    Task<ProductDto?> UpdateProductAsync(int id, UpdateProductDto updateProductDto);
    Task<bool> DeleteProductAsync(int id);
    Task<bool> UpdateStockAsync(int productId, int newStockQuantity);
    Task<bool> ReduceStockAsync(int productId, int quantity);
    Task<bool> ValidateStockAvailabilityAsync(int productId, int requiredQuantity);
}