using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using InventoryService.Services;
using Shared.Models.DTOs;
using Shared.Models.Common;

namespace InventoryService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(IProductService productService, ILogger<ProductsController> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    /// <summary>
    /// Get all products
    /// </summary>
    /// <returns>List of all products</returns>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<ProductDto>>>> GetAllProducts()
    {
        try
        {
            var products = await _productService.GetAllProductsAsync();
            return Ok(ApiResponse<IEnumerable<ProductDto>>.SuccessResponse(products));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all products");
            return StatusCode(500, ApiResponse<IEnumerable<ProductDto>>.ErrorResponse("Internal server error occurred"));
        }
    }

    /// <summary>
    /// Get product by ID
    /// </summary>
    /// <param name="id">Product ID</param>
    /// <returns>Product details</returns>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> GetProduct(int id)
    {
        try
        {
            if (id <= 0)
            {
                return BadRequest(ApiResponse<ProductDto>.ErrorResponse("Invalid product ID"));
            }

            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound(ApiResponse<ProductDto>.ErrorResponse("Product not found"));
            }

            return Ok(ApiResponse<ProductDto>.SuccessResponse(product));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving product with ID {ProductId}", id);
            return StatusCode(500, ApiResponse<ProductDto>.ErrorResponse("Internal server error occurred"));
        }
    }

    /// <summary>
    /// Create a new product
    /// </summary>
    /// <param name="createProductDto">Product creation data</param>
    /// <returns>Created product</returns>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ProductDto>>> CreateProduct([FromBody] CreateProductDto createProductDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return BadRequest(ApiResponse<ProductDto>.ErrorResponse(errors, "Validation failed"));
            }

            var product = await _productService.CreateProductAsync(createProductDto);
            return CreatedAtAction(
                nameof(GetProduct), 
                new { id = product.Id }, 
                ApiResponse<ProductDto>.SuccessResponse(product));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating product {ProductName}", createProductDto.Name);
            return StatusCode(500, ApiResponse<ProductDto>.ErrorResponse("Internal server error occurred"));
        }
    }

    /// <summary>
    /// Update an existing product
    /// </summary>
    /// <param name="id">Product ID</param>
    /// <param name="updateProductDto">Product update data</param>
    /// <returns>Updated product</returns>
    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> UpdateProduct(int id, [FromBody] UpdateProductDto updateProductDto)
    {
        try
        {
            if (id <= 0)
            {
                return BadRequest(ApiResponse<ProductDto>.ErrorResponse("Invalid product ID"));
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return BadRequest(ApiResponse<ProductDto>.ErrorResponse(errors, "Validation failed"));
            }

            var product = await _productService.UpdateProductAsync(id, updateProductDto);
            if (product == null)
            {
                return NotFound(ApiResponse<ProductDto>.ErrorResponse("Product not found"));
            }

            return Ok(ApiResponse<ProductDto>.SuccessResponse(product));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating product with ID {ProductId}", id);
            return StatusCode(500, ApiResponse<ProductDto>.ErrorResponse("Internal server error occurred"));
        }
    }

    /// <summary>
    /// Delete a product
    /// </summary>
    /// <param name="id">Product ID</param>
    /// <returns>Success status</returns>
    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteProduct(int id)
    {
        try
        {
            if (id <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse("Invalid product ID"));
            }

            var result = await _productService.DeleteProductAsync(id);
            if (!result)
            {
                return NotFound(ApiResponse<object>.ErrorResponse("Product not found"));
            }

            return Ok(ApiResponse<object>.SuccessResponse(null, "Product deleted successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting product with ID {ProductId}", id);
            return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error occurred"));
        }
    }

    /// <summary>
    /// Update product stock quantity
    /// </summary>
    /// <param name="id">Product ID</param>
    /// <param name="updateStockDto">Stock update data</param>
    /// <returns>Success status</returns>
    [HttpPut("{id}/stock")]
    public async Task<ActionResult<ApiResponse<object>>> UpdateStock(int id, [FromBody] UpdateStockDto updateStockDto)
    {
        try
        {
            if (id <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse("Invalid product ID"));
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return BadRequest(ApiResponse<object>.ErrorResponse(errors, "Validation failed"));
            }

            var result = await _productService.UpdateStockAsync(id, updateStockDto.StockQuantity);
            if (!result)
            {
                return NotFound(ApiResponse<object>.ErrorResponse("Product not found or invalid stock quantity"));
            }

            return Ok(ApiResponse<object>.SuccessResponse(null, "Stock updated successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating stock for product with ID {ProductId}", id);
            return StatusCode(500, ApiResponse<object>.ErrorResponse("Internal server error occurred"));
        }
    }

    /// <summary>
    /// Validate stock availability for a product
    /// </summary>
    /// <param name="id">Product ID</param>
    /// <param name="quantity">Required quantity</param>
    /// <returns>Stock availability status</returns>
    [HttpGet("{id}/stock/validate")]
    public async Task<ActionResult<ApiResponse<bool>>> ValidateStock(int id, [FromQuery] int quantity)
    {
        try
        {
            if (id <= 0)
            {
                return BadRequest(ApiResponse<bool>.ErrorResponse("Invalid product ID"));
            }

            if (quantity <= 0)
            {
                return BadRequest(ApiResponse<bool>.ErrorResponse("Quantity must be greater than 0"));
            }

            var isAvailable = await _productService.ValidateStockAvailabilityAsync(id, quantity);
            return Ok(ApiResponse<bool>.SuccessResponse(isAvailable));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating stock for product with ID {ProductId}", id);
            return StatusCode(500, ApiResponse<bool>.ErrorResponse("Internal server error occurred"));
        }
    }
}