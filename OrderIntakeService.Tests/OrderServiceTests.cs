using Microsoft.Extensions.Logging.Abstractions;
using OrderIntakeService.Interfaces;
using OrderIntakeService.Models.Domain;
using OrderIntakeService.Services;

namespace OrderIntakeService.Tests;

/// <summary>
/// Unit tests for OrderService business rules (UC-01 through UC-06).
/// All repositories are substituted so no database is needed.
/// </summary>
public class OrderServiceTests
{
    private readonly IOrderRepository _orderRepo;
    private readonly IOrderLineRepository _orderLineRepo;
    private readonly IOrderQueryRepository _orderQueryRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly IProductRepository _productRepo;
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly OrderService _sut;

    public OrderServiceTests()
    {
        _orderRepo = Substitute.For<IOrderRepository>();
        _orderLineRepo = Substitute.For<IOrderLineRepository>();
        _orderQueryRepo = Substitute.For<IOrderQueryRepository>();
        _customerRepo = Substitute.For<ICustomerRepository>();
        _productRepo = Substitute.For<IProductRepository>();
        _connectionFactory = Substitute.For<IDbConnectionFactory>();
        _sut = new OrderService(
            _orderRepo,
            _orderLineRepo,
            _orderQueryRepo,
            _customerRepo,
            _productRepo,
            _connectionFactory,
            NullLogger<OrderService>.Instance
        );
    }

    // ========================================================
    // UC-01: Create order
    // ========================================================

    [Fact]
    public async Task CreateOrder_ValidCustomer_ReturnsSuccess()
    {
        _customerRepo.GetByIdAsync(1).Returns(new Customer { Id = 1, Name = "Anna Jensen" });
        _orderRepo.CreateAsync(1).Returns(42);

        var result = await _sut.CreateOrderAsync(1);

        Assert.True(result.Success);
        Assert.Equal(42, result.Data);
    }

    [Fact]
    public async Task CreateOrder_UnknownCustomer_ReturnsNotFound()
    {
        _customerRepo.GetByIdAsync(999).Returns((Customer?)null);

        var result = await _sut.CreateOrderAsync(999);

        Assert.False(result.Success);
        Assert.True(result.IsNotFound);
    }

    // ========================================================
    // UC-02: Add order line (atomic transaction)
    // ========================================================

    [Fact]
    public async Task AddOrderLine_ValidDraftOrder_ReturnsSuccess()
    {
        _orderLineRepo
            .AddAtomicAsync(1, 1, 2, Arg.Any<IDbConnectionFactory>())
            .Returns(ServiceResult<int>.Ok(10));

        var result = await _sut.AddOrderLineAsync(1, 1, 2);

        Assert.True(result.Success);
        Assert.Equal(10, result.Data);
    }

    [Fact]
    public async Task AddOrderLine_ZeroQuantity_ReturnsFail()
    {
        var result = await _sut.AddOrderLineAsync(1, 1, 0);

        Assert.False(result.Success);
        Assert.Contains("greater than 0", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddOrderLine_NegativeQuantity_ReturnsFail()
    {
        var result = await _sut.AddOrderLineAsync(1, 1, -1);

        Assert.False(result.Success);
        Assert.Contains("greater than 0", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddOrderLine_UnknownProduct_ReturnsNotFound()
    {
        _orderLineRepo
            .AddAtomicAsync(1, 999, 1, Arg.Any<IDbConnectionFactory>())
            .Returns(ServiceResult<int>.NotFound("Product '999' was not found."));

        var result = await _sut.AddOrderLineAsync(1, 999, 1);

        Assert.False(result.Success);
        Assert.True(result.IsNotFound);
    }

    [Fact]
    public async Task AddOrderLine_ConfirmedOrder_ReturnsFail()
    {
        _orderLineRepo
            .AddAtomicAsync(1, 1, 1, Arg.Any<IDbConnectionFactory>())
            .Returns(ServiceResult<int>.Fail("Order '1' cannot be modified (status: Confirmed)."));

        var result = await _sut.AddOrderLineAsync(1, 1, 1);

        Assert.False(result.Success);
        Assert.Contains(
            "cannot be modified",
            result.ErrorMessage,
            StringComparison.OrdinalIgnoreCase
        );
    }

    [Fact]
    public async Task AddOrderLine_DatabaseError_ReturnsFail()
    {
        _orderLineRepo
            .AddAtomicAsync(1, 1, 1, Arg.Any<IDbConnectionFactory>())
            .Returns<ServiceResult<int>>(_ => throw CreateSqlException());

        var result = await _sut.AddOrderLineAsync(1, 1, 1);

        Assert.False(result.Success);
        Assert.Contains("database error", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies that when the atomic transaction fails, no partial side-effects
    /// occur at the service level. Full rollback verification requires an
    /// integration test against a real database.
    /// </summary>
    [Fact]
    public async Task AddOrderLine_AtomicFailure_NoPartialSideEffects()
    {
        _orderLineRepo
            .AddAtomicAsync(1, 1, 1, Arg.Any<IDbConnectionFactory>())
            .Returns<ServiceResult<int>>(_ => throw CreateSqlException());

        await _sut.AddOrderLineAsync(1, 1, 1);

        await _orderRepo.DidNotReceiveWithAnyArgs().CreateAsync(default);
        await _orderRepo.DidNotReceiveWithAnyArgs().UpdateStatusAsync(default, default, default);
        await _orderLineRepo.DidNotReceiveWithAnyArgs().RemoveAsync(default, default);
    }

    // ========================================================
    // UC-03: Remove order line
    // ========================================================

    [Fact]
    public async Task RemoveOrderLine_ValidDraftOrder_ReturnsSuccess()
    {
        var order = DraftOrderWithLine(1, 10);
        _orderQueryRepo.GetByIdWithLinesAsync(1).Returns(order);

        var result = await _sut.RemoveOrderLineAsync(1, 10);

        Assert.True(result.Success);
        await _orderLineRepo.Received(1).RemoveAsync(10, 1);
    }

    [Fact]
    public async Task RemoveOrderLine_ConfirmedOrder_ReturnsFail()
    {
        var order = ConfirmedOrder(1);
        _orderQueryRepo.GetByIdWithLinesAsync(1).Returns(order);

        var result = await _sut.RemoveOrderLineAsync(1, 10);

        Assert.False(result.Success);
        Assert.Contains(
            "cannot be modified",
            result.ErrorMessage,
            StringComparison.OrdinalIgnoreCase
        );
    }

    [Fact]
    public async Task RemoveOrderLine_LineNotOnOrder_ReturnsNotFound()
    {
        var order = DraftOrder(1);
        _orderQueryRepo.GetByIdWithLinesAsync(1).Returns(order);

        var result = await _sut.RemoveOrderLineAsync(1, 999);

        Assert.False(result.Success);
        Assert.True(result.IsNotFound);
    }

    // ========================================================
    // UC-04: Get order
    // ========================================================

    [Fact]
    public async Task GetOrder_ExistingOrder_ReturnsSuccess()
    {
        var order = DraftOrderWithLine(1, 10);
        _orderQueryRepo.GetByIdWithLinesAsync(1).Returns(order);

        var result = await _sut.GetOrderAsync(1);

        Assert.True(result.Success);
        Assert.Equal(1, result.Data!.Id);
        Assert.Single(result.Data.Lines);
    }

    [Fact]
    public async Task GetOrder_UnknownOrder_ReturnsNotFound()
    {
        _orderQueryRepo.GetByIdWithLinesAsync(999).Returns((Order?)null);

        var result = await _sut.GetOrderAsync(999);

        Assert.False(result.Success);
        Assert.True(result.IsNotFound);
    }

    // ========================================================
    // UC-05: Confirm order
    // ========================================================

    [Fact]
    public async Task ConfirmOrder_DraftWithLines_ReturnsSuccess()
    {
        var order = DraftOrderWithLine(1, 10);
        _orderQueryRepo.GetByIdWithLinesAsync(1).Returns(order);

        var result = await _sut.ConfirmOrderAsync(1);

        Assert.True(result.Success);
        await _orderRepo.Received(1).UpdateStatusAsync(1, OrderStatus.Confirmed, OrderStatus.Draft);
    }

    [Fact]
    public async Task ConfirmOrder_EmptyDraft_ReturnsFail()
    {
        var order = DraftOrder(1);
        _orderQueryRepo.GetByIdWithLinesAsync(1).Returns(order);

        var result = await _sut.ConfirmOrderAsync(1);

        Assert.False(result.Success);
        Assert.Contains("no order lines", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ConfirmOrder_AlreadyConfirmed_ReturnsFail()
    {
        var order = ConfirmedOrder(1);
        _orderQueryRepo.GetByIdWithLinesAsync(1).Returns(order);

        var result = await _sut.ConfirmOrderAsync(1);

        Assert.False(result.Success);
        Assert.Contains(
            "cannot be confirmed",
            result.ErrorMessage,
            StringComparison.OrdinalIgnoreCase
        );
    }

    // ========================================================
    // UC-06: Cancel order
    // ========================================================

    [Fact]
    public async Task CancelOrder_DraftOrder_ReturnsSuccess()
    {
        var order = DraftOrder(1);
        _orderQueryRepo.GetByIdWithLinesAsync(1).Returns(order);

        var result = await _sut.CancelOrderAsync(1);

        Assert.True(result.Success);
        await _orderRepo.Received(1).UpdateStatusAsync(1, OrderStatus.Cancelled, OrderStatus.Draft);
    }

    [Fact]
    public async Task CancelOrder_ConfirmedOrder_ReturnsFail()
    {
        var order = ConfirmedOrder(1);
        _orderQueryRepo.GetByIdWithLinesAsync(1).Returns(order);

        var result = await _sut.CancelOrderAsync(1);

        Assert.False(result.Success);
        Assert.Contains(
            "cannot be cancelled",
            result.ErrorMessage,
            StringComparison.OrdinalIgnoreCase
        );
    }

    [Fact]
    public async Task CancelOrder_UnknownOrder_ReturnsNotFound()
    {
        _orderQueryRepo.GetByIdWithLinesAsync(999).Returns((Order?)null);

        var result = await _sut.CancelOrderAsync(999);

        Assert.False(result.Success);
        Assert.True(result.IsNotFound);
    }

    // ========================================================
    // Helpers
    // ========================================================

    private static Order DraftOrder(int id) =>
        new Order
        {
            Id = id,
            CustomerId = 1,
            Status = OrderStatus.Draft,
        };

    private static Order DraftOrderWithLine(int orderId, int lineId) =>
        new Order
        {
            Id = orderId,
            CustomerId = 1,
            Status = OrderStatus.Draft,
            Lines = new List<OrderLine>
            {
                new OrderLine
                {
                    Id = lineId,
                    OrderId = orderId,
                    ProductId = 1,
                    Quantity = 1,
                    UnitPrice = 100m,
                },
            },
        };

    private static Order ConfirmedOrder(int id) =>
        new Order
        {
            Id = id,
            CustomerId = 1,
            Status = OrderStatus.Confirmed,
            Lines = new List<OrderLine>
            {
                new OrderLine
                {
                    Id = 1,
                    OrderId = id,
                    ProductId = 1,
                    Quantity = 1,
                    UnitPrice = 100m,
                },
            },
        };

    /// <summary>
    /// SqlException has no public constructor; create one via reflection for testing purposes.
    /// </summary>
    private static Microsoft.Data.SqlClient.SqlException CreateSqlException() =>
        (Microsoft.Data.SqlClient.SqlException)
            System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(
                typeof(Microsoft.Data.SqlClient.SqlException)
            );
}
