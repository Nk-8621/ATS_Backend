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

    public bool IsActive { get; set; }

    public int CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    public int? ModifiedBy { get; set; }

    public DateTime? ModifiedOn { get; set; }

    [ForeignKey(nameof(CandidateId))]
    public virtual Candidate Candidate { get; set; } = null!;

    [ForeignKey(nameof(RequisitionId))]
    public virtual Requisition Requisition { get; set; } = null!;
}
