namespace OrderIntakeService.Models.Domain;

/// <summary>
/// Represents a product available for ordering.
/// </summary>
public class Product
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public decimal Price { get; init; }
}
