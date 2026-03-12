namespace OrderIntakeService.Models.Responses;

/// <summary>
/// Response returned when a new order is created.
/// </summary>
public class OrderCreatedResponse
{
    public int OrderId { get; init; }
}
