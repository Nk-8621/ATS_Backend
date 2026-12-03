using System.Data.Common;
using Microsoft.Data.SqlClient;

namespace Ats.Repository.Data;

/// <summary>SQL Server connections for the given connection string (ConnectionStrings:Ats).</summary>
public sealed class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Connection string 'Ats' is missing.", nameof(connectionString));
        }
        _connectionString = connectionString;
    }

    public async Task<DbConnection> OpenAsync(CancellationToken ct)
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        return connection;
    }
}
