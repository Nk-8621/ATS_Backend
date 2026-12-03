using Ats.Repository.Requisitions;

namespace Ats.Logic.Requisitions;

public static class RequisitionStatus
{
    public const string Open = "Open";
    public const string OnHold = "On hold";
    public const string Closed = "Closed";

    public static readonly IReadOnlyList<string> All = [Open, OnHold, Closed];
}

/// <summary>Same limits as the database columns and the frontend.</summary>
public static class RequisitionLimits
{
    public const int TitleMax = 150;
    public const int LocationMax = 100;
    public const int OpeningsMin = 1;
    public const int OpeningsMax = 999;
}

/// <summary>One row of the Requisitions list.</summary>
public sealed record RequisitionDto(
    int RequisitionId,
    string ReqCode,
    string Title,
    string Location,
    int Openings,
    string Status,
    int RecruiterUserId,
    string RecruiterName,
    DateTime CreatedOn)
{
    public static RequisitionDto From(RequisitionRecord r) => new(
        r.RequisitionId, r.ReqCode, r.Title, r.Location, r.Openings, r.Status, r.RecruiterUserId, r.RecruiterName, r.CreatedOn);
}

/// <summary>POST /api/requisitions. RecruiterUserId is required for HR Managers; recruiters own what they create.</summary>
public sealed class CreateRequisitionRequest
{
    public string? Title { get; set; }
    public string? Location { get; set; }
    public int? Openings { get; set; }
    public int? RecruiterUserId { get; set; }
}

public sealed class UpdateRequisitionStatusRequest
{
    public string? Status { get; set; }
}

public sealed class AssignRecruiterRequest
{
    public int? RecruiterUserId { get; set; }
}
