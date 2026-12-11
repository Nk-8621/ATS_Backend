using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

/// <summary>
/// A person. Mobile and email are unique, so one person is stored once.
/// The link to a job is in CandidateApplications. Resume and PAN files are Documents with OwnerType 'Candidate'.
/// </summary>
[Table("Candidates")]
public partial class Candidate
{
    [Key]
    public int CandidateId { get; set; }

    [StringLength(100)]
    public string FullName { get; set; } = null!;

    /// <summary>10 digits starting 6-9 (CK_Candidates_Mobile).</summary>
    [StringLength(10)]
    [Unicode(false)]
    public string Mobile { get; set; } = null!;

    [StringLength(254)]
    public string Email { get; set; } = null!;

    [Precision(4, 1)]
    public decimal ExperienceYrs { get; set; }

    [StringLength(100)]
    public string? Location { get; set; }

    [StringLength(100)]
    public string? Qualification { get; set; }

    /// <summary>Required when experience is more than 0 (CK_Candidates_CtcRequired).</summary>
    [Precision(6, 2)]
    public decimal? CtcLpa { get; set; }

    public byte SourceId { get; set; }

    [StringLength(150)]
    public string? CurrentCompany { get; set; }

    [Column(TypeName = "decimal(6, 2)")]
    public decimal? ExpectedCtcLpa { get; set; }

    [StringLength(30)]
    public string? NoticePeriod { get; set; }

    public int CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    public int? ModifiedBy { get; set; }

    public DateTime? ModifiedOn { get; set; }

    [ForeignKey(nameof(SourceId))]
    public virtual CandidateSource Source { get; set; } = null!;
}
