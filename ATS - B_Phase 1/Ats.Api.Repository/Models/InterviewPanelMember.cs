using System.ComponentModel.DataAnnotations.Schema;

namespace Ats.Api.Repository.Models;

[Table("InterviewPanelMembers")]
public partial class InterviewPanelMember
{
    public int InterviewId { get; set; }

    public int InterviewerId { get; set; }

    public bool IsLead { get; set; }

    public virtual Interview Interview { get; set; } = null!;

    public virtual Interviewer Interviewer { get; set; } = null!;
}
