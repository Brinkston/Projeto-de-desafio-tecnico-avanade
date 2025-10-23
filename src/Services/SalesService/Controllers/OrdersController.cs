using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesService.DTOs;
using SalesService.Models;
using SalesService.Services;
using Shared.Models.Common;
using System.Security.Claims;

namespace SalesService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(IOrderService orderService, ILogger<OrdersController> logger)
    {
        _orderService = orderService;
        _logger = logger;
    }

    /// <summary>
    /// Get all orders for the authenticated user
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<OrderDto>>>> GetOrders()
    {
        try
        {
            var customerId = GetCustomerId();
            _logger.LogInformation("Retrieving orders for customer {CustomerId}", customerId);

            var orders = await _orderService.GetOrdersByCustomerIdAsync(customerId);

            return Ok(ApiResponse<List<OrderDto>>.SuccessResponse(orders));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving orders");
            return StatusCode(500, ApiResponse<List<OrderDto>>.ErrorResponse("An error occurred while retrieving orders"));
        }
    }

    /// <summary>
    /// Get all orders (admin only)
    /// </summary>
    [HttpGet("all")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<List<OrderDto>>>> GetAllOrders()
    {
        try
        {
            _logger.LogInformation("Retrieving all orders");

            var orders = await _orderService.GetAllOrdersAsync();

            return Ok(ApiResponse<List<OrderDto>>.SuccessResponse(orders));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all orders");
            return StatusCode(500, ApiResponse<List<OrderDto>>.ErrorResponse("An error occurred while retrieving orders"));
        }
    }

    /// <summary>
    /// Get a specific order by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<OrderDto>>> GetOrder(int id)
    {
        try
        {
            var customerId = GetCustomerId();
            _logger.LogInformation("Retrieving order {OrderId} for customer {CustomerId}", id, customerId);

            var order = await _orderService.GetOrderByIdAsync(id);

            if (order == null)
            {
                return NotFound(ApiResponse<OrderDto>.ErrorResponse("Order not found"));
            }

            // Ensure customer can only access their own orders (unless admin)
            if (order.CustomerId != customerId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return Ok(ApiResponse<OrderDto>.SuccessResponse(order));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving order {OrderId}", id);
            return StatusCode(500, ApiResponse<OrderDto>.ErrorResponse("An error occurred while retrieving the order"));
        }
    }

    /// <summary>
    /// Create a new order
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<OrderDto>>> CreateOrder([FromBody] CreateOrderRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                
                return BadRequest(ApiResponse<OrderDto>.ErrorResponse(errors, "Validation failed"));
            }

            var customerId = GetCustomerId();
            request.CustomerId = customerId; // Override with authenticated user's ID

            _logger.LogInformation("Creating order for customer {CustomerId} with {ItemCount} items", 
                customerId, request.Items.Count);

            var order = await _orderService.CreateOrderAsync(request);

            return CreatedAtAction(
                nameof(GetOrder), 
                new { id = order.Id }, 
                ApiResponse<OrderDto>.SuccessResponse(order));
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid operation while creating order");
            return BadRequest(ApiResponse<OrderDto>.ErrorResponse(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order");
            return StatusCode(500, ApiResponse<OrderDto>.ErrorResponse("An error occurred while creating the order"));
        }
    }

    /// <summary>
    /// Update order status
    /// </summary>
    [HttpPut("{id}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<OrderDto>>> UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                
                return BadRequest(ApiResponse<OrderDto>.ErrorResponse(errors, "Validation failed"));
            }

            _logger.LogInformation("Updating order {OrderId} status to {Status}", id, request.Status);

            var order = await _orderService.UpdateOrderStatusAsync(id, request.Status);

            return Ok(ApiResponse<OrderDto>.SuccessResponse(order));
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid operation while updating order status");
            return BadRequest(ApiResponse<OrderDto>.ErrorResponse(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating order {OrderId} status", id);
            return StatusCode(500, ApiResponse<OrderDto>.ErrorResponse("An error occurred while updating the order status"));
        }
    }

    /// <summary>
    /// Delete an order (admin only, and only for pending/cancelled orders)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteOrder(int id)
    {
        try
        {
            _logger.LogInformation("Deleting order {OrderId}", id);

            var result = await _orderService.DeleteOrderAsync(id);

            if (!result)
            {
                return NotFound(ApiResponse<bool>.ErrorResponse("Order not found"));
            }

            return Ok(ApiResponse<bool>.SuccessResponse(true));
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid operation while deleting order");
            return BadRequest(ApiResponse<bool>.ErrorResponse(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting order {OrderId}", id);
            return StatusCode(500, ApiResponse<bool>.ErrorResponse("An error occurred while deleting the order"));
        }
    }

    private string GetCustomerId()
    {
        // Get customer ID from JWT claims
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
        if (userIdClaim == null)
        {
            throw new UnauthorizedAccessException("User ID not found in token");
        }
        
        return userIdClaim.Value;
    }
}