using System.ComponentModel.DataAnnotations;

namespace OrderIntakeService.Models.Requests;

/// <summary>
/// Input model for updating a product's price.
/// </summary>
public class UpdateProductPriceRequest
{
    [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "Price must be greater than 0.")]
    public decimal Price { get; set; }
}
