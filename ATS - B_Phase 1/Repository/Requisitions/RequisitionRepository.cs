using System.Data;
using System.Data.Common;
using Ats.Repository.Data;

namespace Ats.Repository.Requisitions;

/// <summary>A requisition row joined to its recruiter's name.</summary>
public sealed record RequisitionRecord(
    int RequisitionId,
    string ReqCode,
    string Title,
    string Location,
    int Openings,
    string Status,
    int RecruiterUserId,
    string RecruiterName,
    DateTime CreatedOn);

/// <summary>Values for a new requisition (already validated by Logic).</summary>
public sealed record NewRequisition(string Title, string Location, int Openings, int RecruiterUserId);

public interface IRequisitionRepository
{
    /// <summary>Non-deleted requisitions, newest first. recruiterUserId = null returns all.</summary>
    Task<IReadOnlyList<RequisitionRecord>> ListAsync(int? recruiterUserId, CancellationToken ct);

    Task<RequisitionRecord?> GetAsync(int requisitionId, CancellationToken ct);

    /// <summary>Inserts the requisition (ReqCode, Status 'Open', HireType 'Internal' come from column defaults)
    /// and writes an AuditLog row in the same transaction.</summary>
    Task<RequisitionRecord> CreateAsync(NewRequisition requisition, int createdBy, CancellationToken ct);

    Task<bool> UpdateStatusAsync(int requisitionId, string status, int modifiedBy, CancellationToken ct);

    Task<bool> AssignRecruiterAsync(int requisitionId, int recruiterUserId, int modifiedBy, CancellationToken ct);
}

public sealed class SqlRequisitionRepository(IDbConnectionFactory db) : IRequisitionRepository
{
    private const string SelectRequisition = """
        SELECT r.RequisitionId, r.ReqCode, r.Title, r.Location, r.Openings, r.Status,
               r.RecruiterUserId, u.FullName, r.CreatedOn
        FROM dbo.Requisitions r
        JOIN dbo.Users u ON u.UserId = r.RecruiterUserId
        """;

    public async Task<IReadOnlyList<RequisitionRecord>> ListAsync(int? recruiterUserId, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(ct);
        await using var cmd = conn.CreateCommand($"""
                {SelectRequisition}
                WHERE r.IsDeleted = 0
                  AND (@RecruiterUserId IS NULL OR r.RecruiterUserId = @RecruiterUserId)
                ORDER BY r.RequisitionId DESC;
                """)
            .AddParam("@RecruiterUserId", recruiterUserId, DbType.Int32);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var list = new List<RequisitionRecord>();
        while (await reader.ReadAsync(ct))
        {
            list.Add(Map(reader));
        }
        return list;
    }

    public async Task<RequisitionRecord?> GetAsync(int requisitionId, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(ct);
        return await GetAsync(conn, null, requisitionId, ct);
    }

    public async Task<RequisitionRecord> CreateAsync(NewRequisition requisition, int createdBy, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        int requisitionId;
        string reqCode;
        await using (var insert = conn.CreateCommand("""
                INSERT INTO dbo.Requisitions (Title, Location, Openings, RecruiterUserId, CreatedBy)
                OUTPUT INSERTED.RequisitionId, INSERTED.ReqCode
                VALUES (@Title, @Location, @Openings, @RecruiterUserId, @CreatedBy);
                """, tx)
            .AddParam("@Title", requisition.Title, DbType.String, 150)
            .AddParam("@Location", requisition.Location, DbType.String, 100)
            .AddParam("@Openings", (short)requisition.Openings, DbType.Int16)
            .AddParam("@RecruiterUserId", requisition.RecruiterUserId, DbType.Int32)
            .AddParam("@CreatedBy", createdBy, DbType.Int32))
        {
            await using var reader = await insert.ExecuteReaderAsync(ct);
            await reader.ReadAsync(ct);
            requisitionId = reader.GetInt32(0);
            reqCode = reader.GetString(1);
        }

        await WriteAuditAsync(conn, tx, requisitionId, "Create",
            $"{reqCode} created: {requisition.Title}, {requisition.Location}, {requisition.Openings} opening(s)", createdBy, ct);

        var created = await GetAsync(conn, tx, requisitionId, ct)
            ?? throw new InvalidOperationException("The new requisition could not be read back.");
        await tx.CommitAsync(ct);
        return created;
    }

    public Task<bool> UpdateStatusAsync(int requisitionId, string status, int modifiedBy, CancellationToken ct) =>
        UpdateAsync(requisitionId, "Status = @Value", status, DbType.AnsiString, $"Status set to {status}", modifiedBy, ct);

    public Task<bool> AssignRecruiterAsync(int requisitionId, int recruiterUserId, int modifiedBy, CancellationToken ct) =>
        UpdateAsync(requisitionId, "RecruiterUserId = @Value", recruiterUserId, DbType.Int32,
            $"Recruiter set to user {recruiterUserId}", modifiedBy, ct);

    private async Task<bool> UpdateAsync(int requisitionId, string setClause, object value, DbType type,
        string auditSummary, int modifiedBy, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        int rows;
        await using (var cmd = conn.CreateCommand($"""
                UPDATE dbo.Requisitions
                SET {setClause}, ModifiedBy = @ModifiedBy, ModifiedOn = SYSUTCDATETIME()
                WHERE RequisitionId = @RequisitionId AND IsDeleted = 0;
                """, tx)
            .AddParam("@Value", value, type)
            .AddParam("@ModifiedBy", modifiedBy, DbType.Int32)
            .AddParam("@RequisitionId", requisitionId, DbType.Int32))
        {
            rows = await cmd.ExecuteNonQueryAsync(ct);
        }

        if (rows == 0)
        {
            await tx.RollbackAsync(ct);
            return false;
        }

        await WriteAuditAsync(conn, tx, requisitionId, "Update", auditSummary, modifiedBy, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    private static async Task<RequisitionRecord?> GetAsync(DbConnection conn, DbTransaction? tx, int requisitionId, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand($"{SelectRequisition} WHERE r.RequisitionId = @RequisitionId AND r.IsDeleted = 0;", tx)
            .AddParam("@RequisitionId", requisitionId, DbType.Int32);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    private static async Task WriteAuditAsync(DbConnection conn, DbTransaction tx, int requisitionId, string action,
        string summary, int changedBy, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand("""
                INSERT INTO dbo.AuditLog (EntityName, EntityId, Action, Summary, ChangedBy)
                VALUES ('Requisition', @EntityId, @Action, @Summary, @ChangedBy);
                """, tx)
            .AddParam("@EntityId", requisitionId, DbType.Int32)
            .AddParam("@Action", action, DbType.AnsiString, 10)
            .AddParam("@Summary", summary.Length > 1000 ? summary[..1000] : summary, DbType.String, 1000)
            .AddParam("@ChangedBy", changedBy, DbType.Int32);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static RequisitionRecord Map(DbDataReader r) => new(
        RequisitionId: r.GetInt32(0),
        ReqCode: r.GetString(1),
        Title: r.GetString(2),
        Location: r.GetString(3),
        Openings: r.GetInt16(4),
        Status: r.GetString(5),
        RecruiterUserId: r.GetInt32(6),
        RecruiterName: r.GetString(7),
        CreatedOn: r.GetUtcDateTime(8));
}
