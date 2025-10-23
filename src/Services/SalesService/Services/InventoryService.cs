using SalesService.DTOs;
using SalesService.Services;
using System.Text.Json;
using Polly;
using Polly.CircuitBreaker;
using Polly.Extensions.Http;
using Shared.ExceptionHandling.Exceptions;

namespace SalesService.Services;

public class InventoryService : IInventoryService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<InventoryService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public InventoryService(HttpClient httpClient, ILogger<InventoryService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public async Task<ProductDto?> GetProductAsync(int productId)
    {
        try
        {
            _logger.LogInformation("Fetching product {ProductId} from inventory service", productId);
            
            var response = await _httpClient.GetAsync($"/api/products/{productId}");
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var product = JsonSerializer.Deserialize<ProductDto>(content, _jsonOptions);
                
                _logger.LogInformation("Successfully retrieved product {ProductId}", productId);
                return product;
            }
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Product {ProductId} not found in inventory", productId);
                return null;
            }
            
            _logger.LogError("Failed to retrieve product {ProductId}. Status: {StatusCode}", 
                productId, response.StatusCode);
            throw new ExternalServiceException("InventoryService", $"Failed to retrieve product {productId}", (int)response.StatusCode);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error occurred while fetching product {ProductId}", productId);
            throw new ExternalServiceException("InventoryService", $"Failed to communicate with inventory service for product {productId}", ex);
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Timeout occurred while fetching product {ProductId}", productId);
            throw new ExternalServiceException("InventoryService", $"Timeout while communicating with inventory service for product {productId}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred while fetching product {ProductId}", productId);
            throw;
        }
    }

    public async Task<bool> ValidateStockAsync(int productId, int requestedQuantity)
    {
        try
        {
            _logger.LogInformation("Validating stock for product {ProductId}, requested quantity: {RequestedQuantity}", 
                productId, requestedQuantity);
            
            var product = await GetProductAsync(productId);
            
            if (product == null)
            {
                _logger.LogWarning("Cannot validate stock for non-existent product {ProductId}", productId);
                return false;
            }
            
            var isAvailable = product.StockQuantity >= requestedQuantity;
            
            _logger.LogInformation("Stock validation for product {ProductId}: Available={Available}, Stock={Stock}, Requested={Requested}", 
                productId, isAvailable, product.StockQuantity, requestedQuantity);
            
            return isAvailable;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating stock for product {ProductId}", productId);
            throw;
        }
    }

    public async Task<List<StockValidationResponse>> ValidateMultipleStockAsync(List<StockValidationRequest> requests)
    {
        try
        {
            _logger.LogInformation("Validating stock for {Count} products", requests.Count);
            
            var validationTasks = requests.Select(async request =>
            {
                var product = await GetProductAsync(request.ProductId);
                
                if (product == null)
                {
                    return new StockValidationResponse
                    {
                        IsAvailable = false,
                        AvailableQuantity = 0,
                        Message = $"Product {request.ProductId} not found"
                    };
                }
                
                var isAvailable = product.StockQuantity >= request.RequestedQuantity;
                
                return new StockValidationResponse
                {
                    IsAvailable = isAvailable,
                    AvailableQuantity = product.StockQuantity,
                    Message = isAvailable 
                        ? "Stock available" 
                        : $"Insufficient stock. Available: {product.StockQuantity}, Requested: {request.RequestedQuantity}"
                };
            });
            
            var results = await Task.WhenAll(validationTasks);
            
            _logger.LogInformation("Completed stock validation for {Count} products. Available: {Available}", 
                requests.Count, results.Count(r => r.IsAvailable));
            
            return results.ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating multiple stock items");
            throw;
        }
    }
}