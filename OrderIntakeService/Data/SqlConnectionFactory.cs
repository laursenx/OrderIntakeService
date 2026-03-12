using Microsoft.Data.SqlClient;
using OrderIntakeService.Interfaces;

namespace OrderIntakeService.Data;

/// <inheritdoc />
public class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration configuration)
    {
        _connectionString =
            configuration.GetConnectionString("OrderDb")
            ?? throw new InvalidOperationException(
                "Connection string 'OrderDb' is not configured."
            );
    }

    public SqlConnection CreateConnection() => new SqlConnection(_connectionString);
}
