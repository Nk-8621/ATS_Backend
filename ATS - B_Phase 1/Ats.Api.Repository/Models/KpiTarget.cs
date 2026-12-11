using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

/// <summary>A recruiter's monthly target for one KPI (HR Manager sets it).</summary>
[Table("KpiTargets")]
public partial class KpiTarget
{
    [Key]
    public int KpiTargetId { get; set; }

    public int RecruiterUserId { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string KpiCode { get; set; } = null!;

    [Column(TypeName = "decimal(7, 2)")]
    public decimal TargetValue { get; set; }

    public int? ModifiedBy { get; set; }

    public DateTime? ModifiedOn { get; set; }
}
