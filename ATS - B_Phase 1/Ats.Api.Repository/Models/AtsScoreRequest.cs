using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

/// <summary>
/// One "Generate ATS score" request: the to-do item between the ATS and the Data Science scoring app.
/// Status: Pending -> Processing -> Done | Failed. Only one Pending/Processing row per application (UX_AtsScore_OneOpenPerApplication).
/// </summary>
[Table("AtsScoreRequests")]
public partial class AtsScoreRequest
{
    [Key]
    public int RequestId { get; set; }

    /// <summary>The candidate on one requisition: the score is against that requisition's JD.</summary>
    public int ApplicationId { get; set; }

    /// <summary>The exact resume file that was sent for scoring.</summary>
    public int ResumeDocumentId { get; set; }

    /// <summary>The JD's last change (UTC) when the score was requested. A later JD change marks the score outdated.</summary>
    public DateTime JdUpdatedOn { get; set; }

    [StringLength(12)]
    [Unicode(false)]
    public string Status { get; set; } = null!;

    [Column(TypeName = "decimal(5,2)")]
    public decimal? Score { get; set; }

    /// <summary>JSON array of matched skills, e.g. ["SAP HCM","Payroll"].</summary>
    [StringLength(2000)]
    public string? MatchedSkills { get; set; }

    [StringLength(500)]
    public string? FailReason { get; set; }

    /// <summary>Set when the scoring app picks the row, so two pick-ups at the same moment never get the same row.</summary>
    public Guid? ClaimToken { get; set; }

    public int RequestedBy { get; set; }

    public DateTime RequestedOn { get; set; }

    public DateTime? PickedOn { get; set; }

    public DateTime? CompletedOn { get; set; }

    [ForeignKey(nameof(ApplicationId))]
    public virtual CandidateApplication Application { get; set; } = null!;

    [ForeignKey(nameof(ResumeDocumentId))]
    public virtual Document ResumeDocument { get; set; } = null!;
}
