using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ats.Api.Repository.Models;

/// <summary>One interview round (Round 1 / Round 2 / HR Round) of an application: when, and the feedback.</summary>
[Table("Interviews")]
public partial class Interview
{
    [Key]
    public int InterviewId { get; set; }

    public int ApplicationId { get; set; }

    /// <summary>4 = Round 1, 5 = Round 2, 6 = HR Round (CK_Interviews_Round). One row per round (UQ).</summary>
    public byte StageId { get; set; }

    /// <summary>India local date and time of the interview.</summary>
    public DateTime ScheduledAt { get; set; }

    [StringLength(2000)]
    public string? Feedback { get; set; }

    public int CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    public int? ModifiedBy { get; set; }

    public DateTime? ModifiedOn { get; set; }

    [ForeignKey(nameof(ApplicationId))]
    public virtual CandidateApplication Application { get; set; } = null!;

    [ForeignKey(nameof(StageId))]
    public virtual PipelineStage Stage { get; set; } = null!;
}
