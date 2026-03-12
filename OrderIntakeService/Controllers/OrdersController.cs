using Microsoft.AspNetCore.Mvc;
using OrderIntakeService.Interfaces;
using OrderIntakeService.Models.Requests;
using OrderIntakeService.Models.Responses;

namespace OrderIntakeService.Controllers;

/// <summary>
/// Handles order operations (UC-01 through UC-06).
/// </summary>
[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    /// <summary>
    /// UC-01: Creates a new order for an existing customer.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
    {
        var result = await _orderService.CreateOrderAsync(request.CustomerId);

        if (result.Success)
            return StatusCode(
                StatusCodes.Status201Created,
                new OrderCreatedResponse { OrderId = result.Data }
            );

        if (result.IsNotFound)
            return NotFound(new ErrorResponse { Message = result.ErrorMessage! });

        return BadRequest(new ErrorResponse { Message = result.ErrorMessage! });
    }

    /// <summary>
    /// UC-02: Adds a product line to a Draft order.
    /// </summary>
    [HttpPost("{orderId}/lines")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddOrderLine(
        int orderId,
        [FromBody] AddOrderLineRequest request
    )
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _orderService.AddOrderLineAsync(
            orderId,
            request.ProductId,
            request.Quantity
        );

        if (result.Success)
            return StatusCode(
                StatusCodes.Status201Created,
                new OrderLineCreatedResponse { OrderLineId = result.Data }
            );

        if (result.IsNotFound)
            return NotFound(new ErrorResponse { Message = result.ErrorMessage! });

        return BadRequest(new ErrorResponse { Message = result.ErrorMessage! });
    }

    /// <summary>
    /// UC-03: Removes an order line from a Draft order.
    /// </summary>
    [HttpDelete("{orderId}/lines/{lineId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveOrderLine(int orderId, int lineId)
    {
        var result = await _orderService.RemoveOrderLineAsync(orderId, lineId);

        if (result.Success)
            return NoContent();

        if (result.IsNotFound)
            return NotFound(new ErrorResponse { Message = result.ErrorMessage! });

        return BadRequest(new ErrorResponse { Message = result.ErrorMessage! });
    }

    /// <summary>
    /// UC-04: Returns an order with customer info, lines, status and total.
    /// </summary>
    [HttpGet("{orderId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrder(int orderId)
    {
        var result = await _orderService.GetOrderAsync(orderId);

        if (!result.Success)
            return NotFound(new ErrorResponse { Message = result.ErrorMessage! });

        var order = result.Data!;
        return Ok(
            new OrderResponse
            {
                Id = order.Id,
                CustomerId = order.CustomerId,
                CustomerName = order.CustomerName,
                Status = order.Status.ToString(),
                CreatedAt = order.CreatedAt,
                Total = order.Total,
                Lines = order
                    .Lines.Select(l => new OrderLineResponse
                    {
                        Id = l.Id,
                        ProductId = l.ProductId,
                        ProductName = l.ProductName,
                        Quantity = l.Quantity,
                        UnitPrice = l.UnitPrice,
                        Subtotal = l.Subtotal,
                    })
                    .ToList(),
            }
        );
    }

    /// <summary>
    /// UC-05: Confirms a Draft order with at least one line.
    /// </summary>
    [HttpPut("{orderId}/confirm")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmOrder(int orderId)
    {
        var result = await _orderService.ConfirmOrderAsync(orderId);

        if (result.Success)
            return NoContent();

        if (result.IsNotFound)
            return NotFound(new ErrorResponse { Message = result.ErrorMessage! });

        return BadRequest(new ErrorResponse { Message = result.ErrorMessage! });
    }

    /// <summary>
    /// UC-06: Cancels a Draft order.
    /// </summary>
    [HttpPut("{orderId}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelOrder(int orderId)
    {
        var result = await _orderService.CancelOrderAsync(orderId);

        if (result.Success)
            return NoContent();

        if (result.IsNotFound)
            return NotFound(new ErrorResponse { Message = result.ErrorMessage! });

        return BadRequest(new ErrorResponse { Message = result.ErrorMessage! });
    }
}
