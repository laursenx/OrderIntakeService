using System.ComponentModel.DataAnnotations;

namespace OrderIntakeService.Models.Requests;

/// <summary>
/// Input model for creating a new order.
/// </summary>
public class CreateOrderRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "CustomerId must be greater than 0.")]
    public int CustomerId { get; set; }
}
