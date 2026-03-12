using Microsoft.Data.SqlClient;
using OrderIntakeService.Interfaces;
using OrderIntakeService.Models.Domain;
using SqlDbType = System.Data.SqlDbType;

namespace OrderIntakeService.Data;

/// <inheritdoc />
public class ProductRepository : IProductRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ProductRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        const string sql = """
            SELECT Id, Name, Price
            FROM Products
            WHERE Id = @Id
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = new SqlCommand(sql, connection);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return MapProduct(reader);
    }

    public async Task<IEnumerable<Product>> GetAllAsync()
    {
        const string sql = "SELECT Id, Name, Price FROM Products ORDER BY Name";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = new SqlCommand(sql, connection);
        var products = new List<Product>();

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            products.Add(MapProduct(reader));

        return products;
    }

    public async Task UpdatePriceAsync(int productId, decimal newPrice)
    {
        const string sql = "UPDATE Products SET Price = @Price WHERE Id = @Id";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = new SqlCommand(sql, connection);
        cmd.Parameters.Add("@Price", SqlDbType.Decimal).Value = newPrice;
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = productId;

        var rowsAffected = await cmd.ExecuteNonQueryAsync();
        if (rowsAffected != 1)
            throw new InvalidOperationException(
                $"Expected 1 row affected when updating product '{productId}', but got {rowsAffected}."
            );
    }

    private static Product MapProduct(SqlDataReader reader)
    {
        return new Product
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Name = reader.GetString(reader.GetOrdinal("Name")),
            Price = reader.GetDecimal(reader.GetOrdinal("Price")),
        };
    }
}
