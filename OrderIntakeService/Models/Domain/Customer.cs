namespace OrderIntakeService.Models.Domain;

/// <summary>
/// Represents a customer who can place orders.
/// </summary>
public class Customer
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? Phone { get; init; }
}
