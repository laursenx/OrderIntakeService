using System.ComponentModel.DataAnnotations;

namespace OrderIntakeService.Models.Requests;

/// <summary>
/// Input model for adding an order line.
/// </summary>
public class AddOrderLineRequest
{
    public int ProductId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than 0.")]
    public int Quantity { get; set; }
}
