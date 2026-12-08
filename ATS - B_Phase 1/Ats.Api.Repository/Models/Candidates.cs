
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

[Table("Candidates")]
[Index(nameof(Email), IsUnique = true, Name = "UQ_Candidates_Email")]
[Index(nameof(Mobile), IsUnique = true, Name = "UQ_Candidates_Mobile")]
public partial class Candidate
{
    [Key]
    public int CandidateId { get; set; }

    [Required]
    [StringLength(100)]
    public string FullName { get; set; } = null!;

    [Required]
    [StringLength(10)]
    [Unicode(false)]
    public string Mobile { get; set; } = null!;

    [Required]
    [StringLength(254)]
    public string Email { get; set; } = null!;

    [Column(TypeName = "decimal(4,1)")]
    public decimal ExperienceYrs { get; set; }

    [StringLength(100)]
    public string? Location { get; set; }

    [StringLength(100)]
    public string? Qualification { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal? CtcLpa { get; set; }

    public byte SourceId { get; set; }

    public int CreatedBy { get; set; }

    [Column(TypeName = "datetime2(0)")]
    public DateTime CreatedOn { get; set; }

    public int? ModifiedBy { get; set; }

    [Column(TypeName = "datetime2(0)")]
    public DateTime? ModifiedOn { get; set; }

    

    [ForeignKey(nameof(SourceId))]
    public virtual CandidateSource CandidateSource { get; set; } = null!;
    [ForeignKey(nameof(CreatedBy))]
    public virtual User CreatedByUser { get; set; } = null!;

    [ForeignKey(nameof(ModifiedBy))]
    public virtual User? ModifiedByUser { get; set; }
}

