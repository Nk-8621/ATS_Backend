using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

/// <summary>One panel member's evaluation of one interview.</summary>
[Table("InterviewScorecards")]
public partial class InterviewScorecard
{
    [Key]
    public int ScorecardId { get; set; }

    public int InterviewId { get; set; }

    public int InterviewerId { get; set; }

    public byte OverallRating { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string Recommendation { get; set; } = null!;

    [StringLength(1000)]
    public string Strengths { get; set; } = null!;

    [StringLength(1000)]
    public string? Improvements { get; set; }

    [StringLength(2000)]
    public string Comments { get; set; } = null!;

    public int RecordedBy { get; set; }

    public DateTime RecordedOn { get; set; }

    public DateTime? ModifiedOn { get; set; }

    public virtual Interview Interview { get; set; } = null!;

    public virtual Interviewer Interviewer { get; set; } = null!;

    public virtual ICollection<ScorecardRating> Ratings { get; set; } = new List<ScorecardRating>();
}
