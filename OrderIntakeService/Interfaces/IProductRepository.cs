using OrderIntakeService.Models.Domain;

namespace OrderIntakeService.Interfaces;

/// <summary>
/// Data access contract for product read operations.
/// </summary>
public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id);
    Task<IEnumerable<Product>> GetAllAsync();
    Task UpdatePriceAsync(int productId, decimal newPrice);
}
