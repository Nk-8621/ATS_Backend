using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ats.Api.Repository.Models;

/// <summary>
/// A candidate's profile on one requisition (UQ: one row per candidate per requisition).
/// Call status, screening and stage are updated by the Screening &amp; Calling screen.
/// </summary>
[Table("CandidateApplications")]
public partial class CandidateApplication
{
    [Key]
    public int ApplicationId { get; set; }

    public int CandidateId { get; set; }

    public int RequisitionId { get; set; }

    /// <summary>1 = Not called (CallStatuses).</summary>
    public byte CallStatusId { get; set; }

    public DateOnly? CallDate { get; set; }

    /// <summary>1 = Pending (ScreeningStatuses).</summary>
    public byte ScreeningStatusId { get; set; }

    public byte? StageId { get; set; }

    /// <summary>Client the profile was sent to when moved to Client Submitted (16_submitted_to_client.sql).</summary>
    public string? SubmittedToClient { get; set; }

    /// <summary>The day the profile was sent to the client (20_hr_feedback_and_notice.sql).</summary>
    public DateOnly? SubmittedToClientOn { get; set; }

    public bool IsActive { get; set; }

    /// <summary>When the recruiter should call back (call status "Call back").</summary>
    public DateTime? CallbackAt { get; set; }

    /// <summary>Manual hand-over to KEKA for onboarding (no integration in Phase 1).</summary>
    public DateTime? KekaPushedOn { get; set; }

    public int? KekaPushedBy { get; set; }

    public int CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    public int? ModifiedBy { get; set; }

    public DateTime? ModifiedOn { get; set; }

    [ForeignKey(nameof(CandidateId))]
    public virtual Candidate Candidate { get; set; } = null!;

    [ForeignKey(nameof(RequisitionId))]
    public virtual Requisition Requisition { get; set; } = null!;

    [ForeignKey(nameof(CallStatusId))]
    public virtual CallStatuses CallStatus { get; set; } = null!;

    [ForeignKey(nameof(ScreeningStatusId))]
    public virtual ScreeningStatus ScreeningStatus { get; set; } = null!;

    [ForeignKey(nameof(StageId))]
    public virtual PipelineStage? PipelineStage { get; set; }

    /// <summary>Interview rounds (Round 1 / Round 2 / HR Round) of this application.</summary>
    public virtual ICollection<Interview> Interviews { get; set; } = new List<Interview>();
}
