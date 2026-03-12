namespace OrderIntakeService.Models.Domain;

/// <summary>
/// Represents an order belonging to a customer.
/// Contains business rules for status transitions and line modifications.
/// </summary>
public class Order
{
    public int Id { get; init; }
    public int CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public OrderStatus Status { get; init; }
    public DateTime CreatedAt { get; init; }

    public List<OrderLine> Lines { get; init; } = new();

    /// <summary>
    /// Calculated total: sum of all order line subtotals.
    /// </summary>
    public decimal Total => Lines.Sum(l => l.Subtotal);

    /// <summary>
    /// Returns true if the order is in Draft status and can be modified.
    /// </summary>
    public bool CanModify => Status == OrderStatus.Draft;

    /// <summary>
    /// Returns true if the order can be confirmed (Draft with at least one line).
    /// </summary>
    public bool CanConfirm => Status == OrderStatus.Draft && Lines.Count > 0;

    /// <summary>
    /// Returns true if the order can be cancelled (only from Draft).
    /// </summary>
    public bool CanCancel => Status == OrderStatus.Draft;
}
