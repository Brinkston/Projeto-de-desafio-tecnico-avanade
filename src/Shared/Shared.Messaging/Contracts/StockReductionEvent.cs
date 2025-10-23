namespace Shared.Messaging.Contracts;

/// <summary>
/// Event published when stock needs to be reduced after a successful order
/// </summary>
public class StockReductionEvent : IMessage
{
    public string MessageId { get; set; } = Guid.NewGuid().ToString();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? CorrelationId { get; set; }
    
    /// <summary>
    /// ID of the product whose stock should be reduced
    /// </summary>
    public int ProductId { get; set; }
    
    /// <summary>
    /// Quantity to reduce from stock
    /// </summary>
    public int Quantity { get; set; }
    
    /// <summary>
    /// ID of the order that triggered this stock reduction
    /// </summary>
    public int OrderId { get; set; }
    
    /// <summary>
    /// Customer ID who placed the order
    /// </summary>
    public string CustomerId { get; set; } = string.Empty;
}