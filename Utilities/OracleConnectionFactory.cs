using Oracle.ManagedDataAccess.Client;
using System.Data;

namespace Server.Utilities;

/// <summary>
/// Concrete factory implementation responsible for creating and opening fully managed Oracle database connections.
/// </summary>
public sealed class OracleConnectionFactory : IDbConnectionFactory
{
    private readonly string _defaultConnectionString;

    public OracleConnectionFactory(string defaultConnectionString)
    {
        _defaultConnectionString = defaultConnectionString ?? throw new ArgumentNullException(nameof(defaultConnectionString));
    }

    public async Task<IDbConnection> CreateConnectionAsync(CancellationToken cancellationToken = default)
    {
        return await CreateConnectionAsync(_defaultConnectionString, cancellationToken);
    }

    public async Task<IDbConnection> CreateConnectionAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Connection string cannot be null or empty.", nameof(connectionString));
        }

        var connection = new OracleConnection(connectionString);

        try
        {
            // Oracle internal client handles standard async tasks natively on modern runtime variants
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
