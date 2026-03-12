using OrderIntakeService.Models.Domain;

namespace OrderIntakeService.Interfaces;

/// <summary>
/// Data access contract for order write operations (create, update status).
/// </summary>
public interface IOrderRepository
{
    Task<int> CreateAsync(int customerId);
    Task UpdateStatusAsync(int orderId, OrderStatus newStatus, OrderStatus requiredCurrentStatus);
}
