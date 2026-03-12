using OrderIntakeService.Models.Domain;

namespace OrderIntakeService.Interfaces;

/// <summary>
/// Business logic contract for order use cases (UC-01 through UC-06).
/// </summary>
public interface IOrderService
{
    Task<ServiceResult<int>> CreateOrderAsync(int customerId);
    Task<ServiceResult<int>> AddOrderLineAsync(int orderId, int productId, int quantity);
    Task<ServiceResult> RemoveOrderLineAsync(int orderId, int orderLineId);
    Task<ServiceResult<Order>> GetOrderAsync(int orderId);
    Task<ServiceResult> ConfirmOrderAsync(int orderId);
    Task<ServiceResult> CancelOrderAsync(int orderId);
}
