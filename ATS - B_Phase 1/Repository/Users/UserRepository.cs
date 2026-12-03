using System.Data;
using System.Data.Common;
using Ats.Repository.Data;

namespace Ats.Repository.Users;

/// <summary>Role codes as stored in dbo.Roles.</summary>
public static class RoleCodes
{
    public const string Recruiter = "RECRUITER";
    public const string HrManager = "HR_MANAGER";
}

/// <summary>A row of dbo.Users joined to its role.</summary>
public sealed record UserRecord(int UserId, string Username, string FullName, string RoleCode, bool IsActive);

public interface IUserRepository
{
    Task<UserRecord?> GetByIdAsync(int userId, CancellationToken ct);

    /// <summary>Active users, optionally limited to one role code.</summary>
    Task<IReadOnlyList<UserRecord>> ListActiveAsync(string? roleCode, CancellationToken ct);
}

public sealed class SqlUserRepository(IDbConnectionFactory db) : IUserRepository
{
    private const string SelectUser = """
        SELECT u.UserId, u.Username, u.FullName, r.RoleCode, u.IsActive
        FROM dbo.Users u
        JOIN dbo.Roles r ON r.RoleId = u.RoleId
        """;

    public async Task<UserRecord?> GetByIdAsync(int userId, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(ct);
        await using var cmd = conn.CreateCommand($"{SelectUser} WHERE u.UserId = @UserId;")
            .AddParam("@UserId", userId, DbType.Int32);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    public async Task<IReadOnlyList<UserRecord>> ListActiveAsync(string? roleCode, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(ct);
        await using var cmd = conn.CreateCommand(
                $"{SelectUser} WHERE u.IsActive = 1 AND (@RoleCode IS NULL OR r.RoleCode = @RoleCode) ORDER BY u.FullName;")
            .AddParam("@RoleCode", roleCode, DbType.AnsiString, 30);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var list = new List<UserRecord>();
        while (await reader.ReadAsync(ct))
        {
            list.Add(Map(reader));
        }
        return list;
    }

    private static UserRecord Map(DbDataReader r) =>
        new(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetBoolean(4));
}
