using System.Data;
using System.Data.Common;

namespace Ats.Repository.Data;

/// <summary>Opens database connections. The SQL Server implementation is SqlConnectionFactory.</summary>
public interface IDbConnectionFactory
{
    Task<DbConnection> OpenAsync(CancellationToken ct);
}

/// <summary>Small ADO.NET helpers so repositories stay readable. All SQL uses parameters.</summary>
public static class DbExtensions
{
    public static DbCommand CreateCommand(this DbConnection connection, string sql, DbTransaction? transaction = null)
    {
        var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.Transaction = transaction;
        return cmd;
    }

    public static DbCommand AddParam(this DbCommand cmd, string name, object? value, DbType type, int? size = null)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.DbType = type;
        if (size.HasValue)
        {
            p.Size = size.Value;
        }
        p.Value = value ?? DBNull.Value;
        cmd.Parameters.Add(p);
        return cmd;
    }

    /// <summary>datetime2 values are stored in UTC; mark them so JSON adds the 'Z'.</summary>
    public static DateTime GetUtcDateTime(this DbDataReader reader, int ordinal) =>
        DateTime.SpecifyKind(reader.GetDateTime(ordinal), DateTimeKind.Utc);
}
