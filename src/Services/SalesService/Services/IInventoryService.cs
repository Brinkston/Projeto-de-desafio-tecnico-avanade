using SalesService.DTOs;

namespace SalesService.Services;

public interface IInventoryService
{
    Task<ProductDto?> GetProductAsync(int productId);
    Task<bool> ValidateStockAsync(int productId, int requestedQuantity);
    Task<List<StockValidationResponse>> ValidateMultipleStockAsync(List<StockValidationRequest> requests);
}