using OrderIntakeService.Models.Domain;

namespace OrderIntakeService.Interfaces;

/// <summary>
/// Data access contract for order read operations.
/// </summary>
public interface IOrderQueryRepository
{
    /// <summary>
    /// Returns an order with its lines populated, or null if not found.
    /// </summary>
    Task<Order?> GetByIdWithLinesAsync(int orderId);

    /// <summary>
    /// Returns all orders for a given customer.
    /// </summary>
    Task<IEnumerable<Order>> GetByCustomerIdAsync(int customerId);
}
