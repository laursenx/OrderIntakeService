using System.Data;
using Microsoft.Data.SqlClient;
using OrderIntakeService.Interfaces;
using OrderIntakeService.Models.Domain;
using SqlDbType = System.Data.SqlDbType;

namespace OrderIntakeService.Data;

/// <inheritdoc />
public class OrderLineRepository : IOrderLineRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public OrderLineRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <summary>
    /// Reads the order status and product price with row-level locks,
    /// validates Draft status and product existence, then inserts the order line.
    /// All steps run in a single transaction to prevent race conditions.
    /// </summary>
    public async Task<ServiceResult<int>> AddAtomicAsync(
        int orderId,
        int productId,
        int quantity,
        IDbConnectionFactory connectionFactory
    )
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var transaction = connection.BeginTransaction(IsolationLevel.RepeatableRead);

        try
        {
            // Read order status with lock to prevent concurrent modifications
            var orderStatus = await GetOrderStatusForUpdateAsync(connection, transaction, orderId);
            if (orderStatus is null)
                return ServiceResult<int>.NotFound($"Order '{orderId}' was not found.");

            if (orderStatus != OrderStatus.Draft)
                return ServiceResult<int>.Fail(
                    $"Order '{orderId}' cannot be modified (status: {orderStatus})."
                );

            // Read product price (snapshot)
            var productPrice = await GetProductPriceAsync(connection, transaction, productId);
            if (productPrice is null)
                return ServiceResult<int>.NotFound($"Product '{productId}' was not found.");

            // Insert order line with snapshotted price
            var orderLineId = await InsertOrderLineAsync(
                connection,
                transaction,
                orderId,
                productId,
                quantity,
                productPrice.Value
            );

            await transaction.CommitAsync();
            return ServiceResult<int>.Ok(orderLineId);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task RemoveAsync(int orderLineId, int orderId)
    {
        const string sql = """
            DELETE ol
            FROM OrderLines ol
            INNER JOIN Orders o ON o.Id = ol.OrderId
            WHERE ol.Id = @Id AND o.Id = @OrderId AND o.Status = 0
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = new SqlCommand(sql, connection);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = orderLineId;
        cmd.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;

        var rowsAffected = await cmd.ExecuteNonQueryAsync();
        if (rowsAffected != 1)
            throw new InvalidOperationException(
                $"Expected 1 row affected when deleting order line '{orderLineId}', but got {rowsAffected}."
            );
    }

    private static async Task<OrderStatus?> GetOrderStatusForUpdateAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        int orderId
    )
    {
        const string sql = """
            SELECT Status
            FROM Orders WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id
            """;

        await using var cmd = new SqlCommand(sql, connection, transaction);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = orderId;

        var result = await cmd.ExecuteScalarAsync();
        if (result is null)
            return null;

        return (OrderStatus)(int)result;
    }

    private static async Task<decimal?> GetProductPriceAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        int productId
    )
    {
        const string sql = "SELECT Price FROM Products WHERE Id = @Id";

        await using var cmd = new SqlCommand(sql, connection, transaction);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = productId;

        var result = await cmd.ExecuteScalarAsync();
        if (result is null)
            return null;

        return (decimal)result;
    }

    private static async Task<int> InsertOrderLineAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        int orderId,
        int productId,
        int quantity,
        decimal unitPrice
    )
    {
        const string sql = """
            INSERT INTO OrderLines (OrderId, ProductId, Quantity, UnitPrice)
            OUTPUT INSERTED.Id
            VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice)
            """;

        await using var cmd = new SqlCommand(sql, connection, transaction);
        cmd.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
        cmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
        cmd.Parameters.Add("@Quantity", SqlDbType.Int).Value = quantity;
        cmd.Parameters.Add("@UnitPrice", SqlDbType.Decimal).Value = unitPrice;

        var result = await cmd.ExecuteScalarAsync();
        return (int)result!;
    }
}
