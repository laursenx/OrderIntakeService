using OrderIntakeService.Models.Domain;

namespace OrderIntakeService.Interfaces;

/// <summary>
/// Data access contract for order line write operations (add, remove).
/// </summary>
public interface IOrderLineRepository
{
    /// <summary>
    /// Atomically validates the order is Draft, reads the product price,
    /// and inserts the order line, all within a single SQL transaction.
    /// </summary>
    Task<ServiceResult<int>> AddAtomicAsync(
        int orderId,
        int productId,
        int quantity,
        IDbConnectionFactory connectionFactory
    );

    Task RemoveAsync(int orderLineId, int orderId);
}
