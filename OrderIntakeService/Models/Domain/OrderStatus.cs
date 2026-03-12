namespace OrderIntakeService.Models.Domain;

/// <summary>
/// Represents the lifecycle state of an order.
/// </summary>
public enum OrderStatus
{
    Draft = 0,
    Confirmed = 1,
    Cancelled = 2,
}
