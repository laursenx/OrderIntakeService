using Microsoft.Data.SqlClient;

namespace OrderIntakeService.Interfaces;

/// <summary>
/// Factory for creating SQL connections. Enables testability and DI.
/// </summary>
public interface IDbConnectionFactory
{
    SqlConnection CreateConnection();
}
