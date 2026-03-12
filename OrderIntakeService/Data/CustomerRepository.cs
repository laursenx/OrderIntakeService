using Microsoft.Data.SqlClient;
using OrderIntakeService.Interfaces;
using OrderIntakeService.Models.Domain;
using SqlDbType = System.Data.SqlDbType;

namespace OrderIntakeService.Data;

/// <inheritdoc />
public class CustomerRepository : ICustomerRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public CustomerRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Customer?> GetByIdAsync(int id)
    {
        const string sql = """
            SELECT Id, Name, Email, Phone
            FROM Customers
            WHERE Id = @Id
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = new SqlCommand(sql, connection);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return MapCustomer(reader);
    }

    public async Task<IEnumerable<Customer>> GetAllAsync()
    {
        const string sql = "SELECT Id, Name, Email, Phone FROM Customers ORDER BY Name";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = new SqlCommand(sql, connection);
        var customers = new List<Customer>();

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            customers.Add(MapCustomer(reader));

        return customers;
    }

    private static Customer MapCustomer(SqlDataReader reader)
    {
        return new Customer
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Name = reader.GetString(reader.GetOrdinal("Name")),
            Email = reader.GetString(reader.GetOrdinal("Email")),
            Phone = reader.IsDBNull(reader.GetOrdinal("Phone"))
                ? null
                : reader.GetString(reader.GetOrdinal("Phone")),
        };
    }
}
