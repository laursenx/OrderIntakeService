using Microsoft.Data.SqlClient;
using OrderIntakeService.Interfaces;
using OrderIntakeService.Models.Domain;
using SqlDbType = System.Data.SqlDbType;

namespace OrderIntakeService.Data;

/// <inheritdoc />
public class OrderRepository : IOrderRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public OrderRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<int> CreateAsync(int customerId)
    {
        const string sql = """
            INSERT INTO Orders (CustomerId)
            OUTPUT INSERTED.Id
            VALUES (@CustomerId)
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = new SqlCommand(sql, connection);
        cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;

        var result = await cmd.ExecuteScalarAsync();
        return (int)result!;
    }

    public async Task UpdateStatusAsync(
        int orderId,
        OrderStatus newStatus,
        OrderStatus requiredCurrentStatus
    )
    {
        const string sql =
            "UPDATE Orders SET Status = @NewStatus WHERE Id = @Id AND Status = @CurrentStatus";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = new SqlCommand(sql, connection);
        cmd.Parameters.Add("@NewStatus", SqlDbType.Int).Value = (int)newStatus;
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = orderId;
        cmd.Parameters.Add("@CurrentStatus", SqlDbType.Int).Value = (int)requiredCurrentStatus;

        var rowsAffected = await cmd.ExecuteNonQueryAsync();
        if (rowsAffected != 1)
            throw new InvalidOperationException(
                $"Expected 1 row affected when updating order '{orderId}', but got {rowsAffected}."
            );
    }
}
