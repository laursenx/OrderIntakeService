namespace OrderIntakeService.Models.Domain;

/// <summary>
/// Represents a single line item on an order.
/// UnitPrice is a snapshot of the product price at the time the line was added.
/// </summary>
public class OrderLine
{
    public int Id { get; init; }
    public int OrderId { get; init; }
    public int ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }

    /// <summary>
    /// Historical snapshot of the product price when this line was created.
    /// This value never changes, even if the product price is updated later.
    /// </summary>
    public decimal UnitPrice { get; init; }

    public decimal Subtotal => Quantity * UnitPrice;
}
