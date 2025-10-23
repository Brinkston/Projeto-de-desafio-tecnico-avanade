namespace SalesService.DTOs;

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class StockValidationRequest
{
    public int ProductId { get; set; }
    public int RequestedQuantity { get; set; }
}

public class StockValidationResponse
{
    public bool IsAvailable { get; set; }
    public int AvailableQuantity { get; set; }
    public string Message { get; set; } = string.Empty;
}