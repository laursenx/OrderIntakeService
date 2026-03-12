namespace OrderIntakeService.Models.Responses;

/// <summary>
/// Response returned when an order line is added.
/// </summary>
public class OrderLineCreatedResponse
{
    public int OrderLineId { get; init; }
}
