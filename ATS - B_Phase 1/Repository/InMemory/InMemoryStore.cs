using Ats.Repository.Requisitions;
using Ats.Repository.Users;

namespace Ats.Repository.InMemory;

/// <summary>
/// Development-only storage (Storage = "InMemory"): run the API without SQL Server.
/// Seeded with the same users and requisitions as 03_sample_data.sql. Lost when the API stops.
/// </summary>
public sealed class InMemoryStore
{
    internal readonly object Gate = new();

    internal readonly List<UserRecord> Users =
    [
        new(1, "hrmanager", "HR Manager", RoleCodes.HrManager, true),
        new(2, "anil", "Anil", RoleCodes.Recruiter, true),
        new(3, "priya", "Priya", RoleCodes.Recruiter, true),
        new(4, "kiran", "Kiran", RoleCodes.Recruiter, true),
    ];

    internal readonly List<StoredRequisition> Requisitions =
    [
        new(1, "REQ-101", "SAP HCM Consultant", "Hyderabad", 2, "Open", 2),
        new(2, "REQ-102", "Power BI Developer", "Hyderabad", 1, "Open", 3),
        new(3, "REQ-103", "Business Analyst", "Bengaluru", 3, "Open", 4),
        new(4, "REQ-104", "SAP Fiori Developer", "Hyderabad", 2, "Open", 2),
        new(5, "REQ-105", "HR Executive", "Hyderabad", 1, "Open", 3),
    ];

    internal int NextCode = 106;

    internal sealed class StoredRequisition(int id, string code, string title, string location, int openings, string status, int recruiterUserId)
    {
        public int RequisitionId { get; } = id;
        public string ReqCode { get; } = code;
        public string Title { get; } = title;
        public string Location { get; } = location;
        public int Openings { get; } = openings;
        public string Status { get; set; } = status;
        public int RecruiterUserId { get; set; } = recruiterUserId;
        public DateTime CreatedOn { get; } = DateTime.UtcNow;
    }
}

public sealed class InMemoryUserRepository(InMemoryStore store) : IUserRepository
{
    public Task<UserRecord?> GetByIdAsync(int userId, CancellationToken ct)
    {
        lock (store.Gate)
        {
            return Task.FromResult(store.Users.FirstOrDefault(u => u.UserId == userId));
        }
    }

    public Task<IReadOnlyList<UserRecord>> ListActiveAsync(string? roleCode, CancellationToken ct)
    {
        lock (store.Gate)
        {
            IReadOnlyList<UserRecord> list = store.Users
                .Where(u => u.IsActive && (roleCode is null || u.RoleCode == roleCode))
                .OrderBy(u => u.FullName)
                .ToList();
            return Task.FromResult(list);
        }
    }
}

public sealed class InMemoryRequisitionRepository(InMemoryStore store) : IRequisitionRepository
{
    public Task<IReadOnlyList<RequisitionRecord>> ListAsync(int? recruiterUserId, CancellationToken ct)
    {
        lock (store.Gate)
        {
            IReadOnlyList<RequisitionRecord> list = store.Requisitions
                .Where(r => recruiterUserId is null || r.RecruiterUserId == recruiterUserId)
                .OrderByDescending(r => r.RequisitionId)
                .Select(ToRecord)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<RequisitionRecord?> GetAsync(int requisitionId, CancellationToken ct)
    {
        lock (store.Gate)
        {
            var r = store.Requisitions.FirstOrDefault(x => x.RequisitionId == requisitionId);
            return Task.FromResult(r is null ? null : ToRecord(r));
        }
    }

    public Task<RequisitionRecord> CreateAsync(NewRequisition requisition, int createdBy, CancellationToken ct)
    {
        lock (store.Gate)
        {
            var id = store.Requisitions.Count == 0 ? 1 : store.Requisitions.Max(r => r.RequisitionId) + 1;
            var stored = new InMemoryStore.StoredRequisition(id, $"REQ-{store.NextCode++}", requisition.Title,
                requisition.Location, requisition.Openings, "Open", requisition.RecruiterUserId);
            store.Requisitions.Add(stored);
            return Task.FromResult(ToRecord(stored));
        }
    }

    public Task<bool> UpdateStatusAsync(int requisitionId, string status, int modifiedBy, CancellationToken ct)
    {
        lock (store.Gate)
        {
            var r = store.Requisitions.FirstOrDefault(x => x.RequisitionId == requisitionId);
            if (r is null) return Task.FromResult(false);
            r.Status = status;
            return Task.FromResult(true);
        }
    }

    public Task<bool> AssignRecruiterAsync(int requisitionId, int recruiterUserId, int modifiedBy, CancellationToken ct)
    {
        lock (store.Gate)
        {
            var r = store.Requisitions.FirstOrDefault(x => x.RequisitionId == requisitionId);
            if (r is null) return Task.FromResult(false);
            r.RecruiterUserId = recruiterUserId;
            return Task.FromResult(true);
        }
    }

    private RequisitionRecord ToRecord(InMemoryStore.StoredRequisition r) => new(
        r.RequisitionId, r.ReqCode, r.Title, r.Location, r.Openings, r.Status, r.RecruiterUserId,
        store.Users.FirstOrDefault(u => u.UserId == r.RecruiterUserId)?.FullName ?? "Unknown",
        r.CreatedOn);
}
