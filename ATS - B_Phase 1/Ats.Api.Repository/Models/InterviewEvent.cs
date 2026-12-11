using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

/// <summary>History of an interview: Scheduled, Rescheduled, Edited, Cancelled, NoShow, Feedback.</summary>
[Table("InterviewEvents")]
public partial class InterviewEvent
{
    [Key]
    public long EventId { get; set; }

    public int InterviewId { get; set; }

    [StringLength(12)]
    [Unicode(false)]
    public string EventType { get; set; } = null!;

    [StringLength(500)]
    public string Details { get; set; } = null!;

    public int CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    public virtual Interview Interview { get; set; } = null!;

    public virtual User CreatedByUser { get; set; } = null!;
}
