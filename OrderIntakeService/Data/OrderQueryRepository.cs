using Microsoft.Data.SqlClient;
using OrderIntakeService.Interfaces;
using OrderIntakeService.Models.Domain;
using SqlDbType = System.Data.SqlDbType;

namespace OrderIntakeService.Data;

/// <inheritdoc />
public class OrderQueryRepository : IOrderQueryRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public OrderQueryRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Order?> GetByIdWithLinesAsync(int orderId)
    {
        const string orderSql = """
            SELECT o.Id, o.CustomerId, c.Name AS CustomerName, o.Status, o.CreatedAt
            FROM Orders o
            INNER JOIN Customers c ON c.Id = o.CustomerId
            WHERE o.Id = @Id
            """;

        const string linesSql = """
            SELECT ol.Id, ol.OrderId, ol.ProductId, p.Name AS ProductName, ol.Quantity, ol.UnitPrice
            FROM OrderLines ol
            INNER JOIN Products p ON p.Id = ol.ProductId
            WHERE ol.OrderId = @OrderId
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        // Read order
        Order? order;
        await using (var cmd = new SqlCommand(orderSql, connection))
        {
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = orderId;

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return null;

            order = MapOrder(reader);
        }

        // Read order lines
        await using (var cmd = new SqlCommand(linesSql, connection))
        {
            cmd.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                order.Lines.Add(MapOrderLine(reader));
        }

        return order;
    }

    public async Task<IEnumerable<Order>> GetByCustomerIdAsync(int customerId)
    {
        const string sql = """
            SELECT Id, CustomerId, Status, CreatedAt
            FROM Orders
            WHERE CustomerId = @CustomerId
            ORDER BY CreatedAt DESC
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = new SqlCommand(sql, connection);
        cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;

        var orders = new List<Order>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            orders.Add(MapOrder(reader));

        return orders;
    }

    private static Order MapOrder(SqlDataReader reader)
    {
        return new Order
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            CustomerId = reader.GetInt32(reader.GetOrdinal("CustomerId")),
            CustomerName = reader.GetString(reader.GetOrdinal("CustomerName")),
            Status = (OrderStatus)reader.GetInt32(reader.GetOrdinal("Status")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
        };
    }

    private static OrderLine MapOrderLine(SqlDataReader reader)
    {
        return new OrderLine
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            OrderId = reader.GetInt32(reader.GetOrdinal("OrderId")),
            ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
            ProductName = reader.GetString(reader.GetOrdinal("ProductName")),
            Quantity = reader.GetInt32(reader.GetOrdinal("Quantity")),
            UnitPrice = reader.GetDecimal(reader.GetOrdinal("UnitPrice")),
        };
    }
}
