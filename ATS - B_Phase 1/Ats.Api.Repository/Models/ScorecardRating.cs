using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ats.Api.Repository.Models;

[Table("ScorecardRatings")]
public partial class ScorecardRating
{
    public int ScorecardId { get; set; }

    [StringLength(100)]
    public string Criterion { get; set; } = null!;

    public bool IsRoleSpecific { get; set; }

    public byte Rating { get; set; }

    public virtual InterviewScorecard Scorecard { get; set; } = null!;
}
