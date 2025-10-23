using SalesService.Models;
using System.ComponentModel.DataAnnotations;

namespace SalesService.DTOs;

public class CreateOrderRequest
{
    [Required(ErrorMessage = "Customer ID is required")]
    public string CustomerId { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Order items are required")]
    [MinLength(1, ErrorMessage = "At least one order item is required")]
    public List<CreateOrderItemRequest> Items { get; set; } = new List<CreateOrderItemRequest>();
}

public class CreateOrderItemRequest
{
    [Required(ErrorMessage = "Product ID is required")]
    [Range(1, int.MaxValue, ErrorMessage = "Product ID must be greater than 0")]
    public int ProductId { get; set; }
    
    [Required(ErrorMessage = "Quantity is required")]
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
    public int Quantity { get; set; }
}

public class OrderDto
{
    public int Id { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public OrderStatus Status { get; set; }
    public decimal TotalAmount { get; set; }
    public List<OrderItemDto> Items { get; set; } = new List<OrderItemDto>();
}

public class OrderItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice => Quantity * UnitPrice;
}

public class UpdateOrderStatusRequest
{
    [Required(ErrorMessage = "Status is required")]
    public OrderStatus Status { get; set; }
}