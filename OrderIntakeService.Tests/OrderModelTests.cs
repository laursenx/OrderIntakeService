using OrderIntakeService.Models.Domain;

namespace OrderIntakeService.Tests;

/// <summary>
/// Unit tests for domain model business rules on Order.
/// No database or mocking needed, pure in-memory model tests.
/// </summary>
public class OrderModelTests
{
    // --- CanModify ---

    [Fact]
    public void CanModify_DraftOrder_ReturnsTrue()
    {
        var order = CreateOrder(OrderStatus.Draft);
        Assert.True(order.CanModify);
    }

    [Fact]
    public void CanModify_ConfirmedOrder_ReturnsFalse()
    {
        var order = CreateOrder(OrderStatus.Confirmed);
        Assert.False(order.CanModify);
    }

    [Fact]
    public void CanModify_CancelledOrder_ReturnsFalse()
    {
        var order = CreateOrder(OrderStatus.Cancelled);
        Assert.False(order.CanModify);
    }

    // --- CanConfirm ---

    [Fact]
    public void CanConfirm_DraftWithLines_ReturnsTrue()
    {
        var order = CreateOrder(OrderStatus.Draft, withLine: true);
        Assert.True(order.CanConfirm);
    }

    [Fact]
    public void CanConfirm_DraftWithoutLines_ReturnsFalse()
    {
        var order = CreateOrder(OrderStatus.Draft);
        Assert.False(order.CanConfirm);
    }

    [Fact]
    public void CanConfirm_ConfirmedOrder_ReturnsFalse()
    {
        var order = CreateOrder(OrderStatus.Confirmed, withLine: true);
        Assert.False(order.CanConfirm);
    }

    // --- CanCancel ---

    [Fact]
    public void CanCancel_DraftOrder_ReturnsTrue()
    {
        var order = CreateOrder(OrderStatus.Draft);
        Assert.True(order.CanCancel);
    }

    [Fact]
    public void CanCancel_ConfirmedOrder_ReturnsFalse()
    {
        var order = CreateOrder(OrderStatus.Confirmed);
        Assert.False(order.CanCancel);
    }

    [Fact]
    public void CanCancel_CancelledOrder_ReturnsFalse()
    {
        var order = CreateOrder(OrderStatus.Cancelled);
        Assert.False(order.CanCancel);
    }

    // --- Total ---

    [Fact]
    public void Total_EmptyOrder_ReturnsZero()
    {
        var order = CreateOrder(OrderStatus.Draft);
        Assert.Equal(0m, order.Total);
    }

    [Fact]
    public void Total_WithLines_ReturnsSumOfSubtotals()
    {
        var order = new Order
        {
            Id = 1,
            CustomerId = 1,
            Status = OrderStatus.Draft,
            Lines = new List<OrderLine>
            {
                new OrderLine
                {
                    Id = 1,
                    OrderId = 1,
                    ProductId = 1,
                    Quantity = 2,
                    UnitPrice = 299.00m,
                },
                new OrderLine
                {
                    Id = 2,
                    OrderId = 1,
                    ProductId = 2,
                    Quantity = 1,
                    UnitPrice = 899.00m,
                },
            },
        };

        // 2 * 299.00 + 1 * 899.00 = 1497.00
        Assert.Equal(1497.00m, order.Total);
    }

    // --- OrderLine.Subtotal ---

    [Fact]
    public void OrderLine_Subtotal_ReturnsQuantityTimesUnitPrice()
    {
        var line = new OrderLine { Quantity = 3, UnitPrice = 749.00m };
        Assert.Equal(2247.00m, line.Subtotal);
    }

    // --- Historical price snapshot ---

    [Fact]
    public void OrderLine_UnitPrice_IsHistoricalSnapshot()
    {
        // UnitPrice is set at creation time (init-only) and represents
        // the product price when the line was added, not the current price.
        var line = new OrderLine
        {
            Id = 1,
            OrderId = 1,
            ProductId = 1,
            Quantity = 2,
            UnitPrice = 299.00m,
        };

        // Subtotal uses the snapshotted price, not any external product price
        Assert.Equal(299.00m, line.UnitPrice);
        Assert.Equal(598.00m, line.Subtotal);
    }

    // --- Helpers ---

    private static Order CreateOrder(OrderStatus status, bool withLine = false)
    {
        var order = new Order
        {
            Id = 1,
            CustomerId = 1,
            Status = status,
        };

        if (withLine)
            order.Lines.Add(
                new OrderLine
                {
                    Id = 1,
                    OrderId = 1,
                    ProductId = 1,
                    Quantity = 1,
                    UnitPrice = 100m,
                }
            );

        return order;
    }
}
