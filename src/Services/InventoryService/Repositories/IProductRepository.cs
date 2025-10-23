using Shared.Models.Entities;

namespace InventoryService.Repositories;

public interface IProductRepository
{
    Task<IEnumerable<Product>> GetAllAsync();
    Task<Product?> GetByIdAsync(int id);
    Task<Product> CreateAsync(Product product);
    Task<Product> UpdateAsync(Product product);
    Task<bool> DeleteAsync(int id);
    Task<bool> UpdateStockAsync(int productId, int newStockQuantity);
    Task<bool> ReduceStockAsync(int productId, int quantity);
    Task<bool> ExistsAsync(int id);
}