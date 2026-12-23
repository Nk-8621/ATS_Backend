using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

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

    /// <summary>Technical, Managerial, HR or Client.</summary>
    [StringLength(12)]
    [Unicode(false)]
    public string RoundType { get; set; } = "Technical";

    public short DurationMin { get; set; } = 45;

    /// <summary>Online, Offline or Telephonic.</summary>
    [StringLength(10)]
    [Unicode(false)]
    public string Mode { get; set; } = "Online";

    [StringLength(40)]
    public string? Platform { get; set; }

    [StringLength(500)]
    public string? MeetingLink { get; set; }

    [StringLength(200)]
    public string? Location { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string? ContactPhone { get; set; }

    [StringLength(1000)]
    public string? CandidateNote { get; set; }

    [StringLength(1000)]
    public string? PanelNote { get; set; }

    /// <summary>Scheduled, Completed (all scorecards in), Cancelled or NoShow.</summary>
    [StringLength(10)]
    [Unicode(false)]
    public string Status { get; set; } = "Scheduled";

    public byte RescheduleCount { get; set; }

    /// <summary>Panel decision once every scorecard is in: Strongly Recommend, Recommend or Not Recommend (Selected / Further round / On hold / Rejected before 23 Dec).</summary>
    [StringLength(20)]
    [Unicode(false)]
    public string? Outcome { get; set; }

    [StringLength(200)]
    public string? CancelReason { get; set; }

    public DateTime? CancelledOn { get; set; }

    public int? CancelledBy { get; set; }

    public int CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    public int? ModifiedBy { get; set; }

    public DateTime? ModifiedOn { get; set; }

    [ForeignKey(nameof(ApplicationId))]
    public virtual CandidateApplication Application { get; set; } = null!;

    [ForeignKey(nameof(StageId))]
    public virtual PipelineStage Stage { get; set; } = null!;

    public virtual ICollection<InterviewPanelMember> PanelMembers { get; set; } = new List<InterviewPanelMember>();

    public virtual ICollection<InterviewScorecard> Scorecards { get; set; } = new List<InterviewScorecard>();

    public virtual ICollection<InterviewEvent> Events { get; set; } = new List<InterviewEvent>();
}
