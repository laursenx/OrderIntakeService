namespace OrderIntakeService.Models.Responses;

/// <summary>
/// Response for a single order line.
/// </summary>
public class OrderLineResponse
{
    public int Id { get; init; }
    public int ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal Subtotal { get; init; }
}
