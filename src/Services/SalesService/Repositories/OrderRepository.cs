using Microsoft.EntityFrameworkCore;
using SalesService.Data;
using SalesService.Models;

namespace SalesService.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly SalesDbContext _context;
    private readonly ILogger<OrderRepository> _logger;

    public OrderRepository(SalesDbContext context, ILogger<OrderRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Order?> GetByIdAsync(int id)
    {
        try
        {
            _logger.LogInformation("Retrieving order with ID {OrderId}", id);
            
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id);
            
            if (order != null)
            {
                _logger.LogInformation("Successfully retrieved order {OrderId}", id);
            }
            else
            {
                _logger.LogWarning("Order {OrderId} not found", id);
            }
            
            return order;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving order {OrderId}", id);
            throw;
        }
    }

    public async Task<List<Order>> GetByCustomerIdAsync(string customerId)
    {
        try
        {
            _logger.LogInformation("Retrieving orders for customer {CustomerId}", customerId);
            
            var orders = await _context.Orders
                .Include(o => o.Items)
                .Where(o => o.CustomerId == customerId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
            
            _logger.LogInformation("Retrieved {Count} orders for customer {CustomerId}", orders.Count, customerId);
            
            return orders;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving orders for customer {CustomerId}", customerId);
            throw;
        }
    }

    public async Task<List<Order>> GetAllAsync()
    {
        try
        {
            _logger.LogInformation("Retrieving all orders");
            
            var orders = await _context.Orders
                .Include(o => o.Items)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
            
            _logger.LogInformation("Retrieved {Count} orders", orders.Count);
            
            return orders;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all orders");
            throw;
        }
    }

    public async Task<Order> CreateAsync(Order order)
    {
        try
        {
            _logger.LogInformation("Creating new order for customer {CustomerId} with {ItemCount} items", 
                order.CustomerId, order.Items.Count);
            
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            
            // Reload the order with items to get generated IDs
            var createdOrder = await GetByIdAsync(order.Id);
            
            _logger.LogInformation("Successfully created order {OrderId}", order.Id);
            
            return createdOrder!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order for customer {CustomerId}", order.CustomerId);
            throw;
        }
    }

    public async Task<Order> UpdateAsync(Order order)
    {
        try
        {
            _logger.LogInformation("Updating order {OrderId}", order.Id);
            
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Successfully updated order {OrderId}", order.Id);
            
            return order;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating order {OrderId}", order.Id);
            throw;
        }
    }

    public async Task<bool> DeleteAsync(int id)
    {
        try
        {
            _logger.LogInformation("Deleting order {OrderId}", id);
            
            var order = await _context.Orders.FindAsync(id);
            if (order == null)
            {
                _logger.LogWarning("Order {OrderId} not found for deletion", id);
                return false;
            }
            
            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Successfully deleted order {OrderId}", id);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting order {OrderId}", id);
            throw;
        }
    }

    public async Task<bool> ExistsAsync(int id)
    {
        try
        {
            return await _context.Orders.AnyAsync(o => o.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if order {OrderId} exists", id);
            throw;
        }
    }
}