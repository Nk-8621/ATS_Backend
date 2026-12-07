using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ats.Api.Repository.Models;

/// <summary>One JD per requisition (UQ_JobDescriptions_Requisition). Key skills or responsibilities is required.</summary>
[Table("JobDescriptions")]
public partial class JobDescription
{
    [Key]
    public int JobDescriptionId { get; set; }

    public int RequisitionId { get; set; }

    [StringLength(50)]
    public string? ExperienceRequired { get; set; }

    [StringLength(150)]
    public string? Qualification { get; set; }

    [StringLength(50)]
    public string? BudgetRange { get; set; }

    [StringLength(50)]
    public string? NoticePeriod { get; set; }

    [StringLength(1000)]
    public string? KeySkills { get; set; }

    [StringLength(4000)]
    public string? Responsibilities { get; set; }

    /// <summary>The current JD file (Documents row with DocType = 'JD'), if one is attached.</summary>
    public int? JdDocumentId { get; set; }

    public int CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    public int? ModifiedBy { get; set; }

    public DateTime? ModifiedOn { get; set; }

    public virtual Requisition Requisition { get; set; } = null!;

    [ForeignKey(nameof(JdDocumentId))]
    public virtual Document? JdDocument { get; set; }
}
