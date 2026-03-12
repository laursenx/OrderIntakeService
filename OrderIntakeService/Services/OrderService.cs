using System.Data.Common;
using OrderIntakeService.Interfaces;
using OrderIntakeService.Models.Domain;

namespace OrderIntakeService.Services;

/// <inheritdoc />
public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderLineRepository _orderLineRepository;
    private readonly IOrderQueryRepository _orderQueryRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IProductRepository _productRepository;
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        IOrderRepository orderRepository,
        IOrderLineRepository orderLineRepository,
        IOrderQueryRepository orderQueryRepository,
        ICustomerRepository customerRepository,
        IProductRepository productRepository,
        IDbConnectionFactory connectionFactory,
        ILogger<OrderService> logger
    )
    {
        _orderRepository = orderRepository;
        _orderLineRepository = orderLineRepository;
        _orderQueryRepository = orderQueryRepository;
        _customerRepository = customerRepository;
        _productRepository = productRepository;
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    /// <summary>
    /// UC-01: Creates a new Draft order for an existing customer.
    /// </summary>
    public async Task<ServiceResult<int>> CreateOrderAsync(int customerId)
    {
        var customer = await _customerRepository.GetByIdAsync(customerId);
        if (customer is null)
            return ServiceResult<int>.NotFound($"Customer '{customerId}' was not found.");

        var orderId = await _orderRepository.CreateAsync(customerId);
        return ServiceResult<int>.Ok(orderId);
    }

    /// <summary>
    /// UC-02: Adds a product line to a Draft order.
    /// Reads order status, snapshots product price, and inserts the line
    /// atomically within a single SQL transaction.
    /// </summary>
    public async Task<ServiceResult<int>> AddOrderLineAsync(
        int orderId,
        int productId,
        int quantity
    )
    {
        if (quantity <= 0)
            return ServiceResult<int>.Fail("Quantity must be greater than 0.");

        try
        {
            return await _orderLineRepository.AddAtomicAsync(
                orderId,
                productId,
                quantity,
                _connectionFactory
            );
        }
        catch (DbException ex)
        {
            _logger.LogError(
                ex,
                "Database error adding order line to order {OrderId} for product {ProductId}",
                orderId,
                productId
            );
            return ServiceResult<int>.Fail(
                "A database error occurred. The order line was not added."
            );
        }
    }

    /// <summary>
    /// UC-03: Removes an order line from a Draft order.
    /// </summary>
    public async Task<ServiceResult> RemoveOrderLineAsync(int orderId, int orderLineId)
    {
        var order = await _orderQueryRepository.GetByIdWithLinesAsync(orderId);
        if (order is null)
            return ServiceResult.NotFound($"Order '{orderId}' was not found.");

        if (!order.CanModify)
            return ServiceResult.Fail(
                $"Order '{orderId}' cannot be modified (status: {order.Status})."
            );

        var line = order.Lines.FirstOrDefault(l => l.Id == orderLineId);
        if (line is null)
            return ServiceResult.NotFound(
                $"Order line '{orderLineId}' was not found on order '{orderId}'."
            );

        try
        {
            await _orderLineRepository.RemoveAsync(orderLineId, orderId);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(
                ex,
                "Concurrent modification detected removing line {OrderLineId} from order {OrderId}",
                orderLineId,
                orderId
            );
            return ServiceResult.Fail(
                $"Order '{orderId}' was modified by another request. Please try again."
            );
        }

        return ServiceResult.Ok();
    }

    /// <summary>
    /// UC-04: Returns an order with customer info, lines, status and total.
    /// </summary>
    public async Task<ServiceResult<Order>> GetOrderAsync(int orderId)
    {
        var order = await _orderQueryRepository.GetByIdWithLinesAsync(orderId);
        if (order is null)
            return ServiceResult<Order>.NotFound($"Order '{orderId}' was not found.");

        return ServiceResult<Order>.Ok(order);
    }

    /// <summary>
    /// UC-05: Confirms a Draft order that has at least one line.
    /// </summary>
    public async Task<ServiceResult> ConfirmOrderAsync(int orderId)
    {
        var order = await _orderQueryRepository.GetByIdWithLinesAsync(orderId);
        if (order is null)
            return ServiceResult.NotFound($"Order '{orderId}' was not found.");

        if (!order.CanConfirm)
        {
            if (order.Status != OrderStatus.Draft)
                return ServiceResult.Fail(
                    $"Order '{orderId}' cannot be confirmed (status: {order.Status})."
                );

            return ServiceResult.Fail(
                $"Order '{orderId}' cannot be confirmed because it has no order lines."
            );
        }

        try
        {
            await _orderRepository.UpdateStatusAsync(
                orderId,
                OrderStatus.Confirmed,
                OrderStatus.Draft
            );
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(
                ex,
                "Concurrent modification detected confirming order {OrderId}",
                orderId
            );
            return ServiceResult.Fail(
                $"Order '{orderId}' was modified by another request. Please try again."
            );
        }

        return ServiceResult.Ok();
    }

    /// <summary>
    /// UC-06: Cancels a Draft order.
    /// </summary>
    public async Task<ServiceResult> CancelOrderAsync(int orderId)
    {
        var order = await _orderQueryRepository.GetByIdWithLinesAsync(orderId);
        if (order is null)
            return ServiceResult.NotFound($"Order '{orderId}' was not found.");

        if (!order.CanCancel)
            return ServiceResult.Fail(
                $"Order '{orderId}' cannot be cancelled (status: {order.Status})."
            );

        try
        {
            await _orderRepository.UpdateStatusAsync(
                orderId,
                OrderStatus.Cancelled,
                OrderStatus.Draft
            );
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(
                ex,
                "Concurrent modification detected cancelling order {OrderId}",
                orderId
            );
            return ServiceResult.Fail(
                $"Order '{orderId}' was modified by another request. Please try again."
            );
        }

        return ServiceResult.Ok();
    }
}
