namespace OrderIntakeService.Models.Responses;

/// <summary>
/// Response returned when an order is retrieved (UC-04).
/// Includes customer info, lines, status and computed total.
/// </summary>
public class OrderResponse
{
    public int Id { get; init; }
    public int CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public List<OrderLineResponse> Lines { get; init; } = new();
    public decimal Total { get; init; }
}
