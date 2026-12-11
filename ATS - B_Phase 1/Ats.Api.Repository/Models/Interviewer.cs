using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ats.Api.Repository.Models;

/// <summary>A person who can sit on an interview panel (not necessarily an ATS user).</summary>
[Table("Interviewers")]
public partial class Interviewer
{
    [Key]
    public int InterviewerId { get; set; }

    [StringLength(100)]
    public string FullName { get; set; } = null!;

    [StringLength(100)]
    public string? Title { get; set; }

    [StringLength(100)]
    public string? Department { get; set; }

    [StringLength(254)]
    public string? Email { get; set; }

    public int? UserId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedOn { get; set; }
}
