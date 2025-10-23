using System.ComponentModel.DataAnnotations;

namespace Shared.Models.Entities;

public class Order
{
    public int Id { get; set; }
    
    [Required(ErrorMessage = "Customer ID is required")]
    [StringLength(255, ErrorMessage = "Customer ID cannot exceed 255 characters")]
    public string CustomerId { get; set; } = string.Empty;
    
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    
    [Required(ErrorMessage = "Order status is required")]
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    
    [Required(ErrorMessage = "Total amount is required")]
    [Range(0, double.MaxValue, ErrorMessage = "Total amount cannot be negative")]
    public decimal TotalAmount { get; set; }
    
    public List<OrderItem> Items { get; set; } = new();
}

public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    Processing = 2,
    Shipped = 3,
    Delivered = 4,
    Cancelled = 5
}