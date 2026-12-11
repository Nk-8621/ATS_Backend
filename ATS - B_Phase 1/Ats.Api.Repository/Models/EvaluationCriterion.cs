using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

/// <summary>What a scorecard rates for a round type (seeded by 08_phase1_schema.sql).</summary>
[Table("EvaluationCriteria")]
public partial class EvaluationCriterion
{
    [Key]
    public short CriterionId { get; set; }

    [StringLength(12)]
    [Unicode(false)]
    public string RoundType { get; set; } = null!;

    [StringLength(100)]
    public string Name { get; set; } = null!;

    [StringLength(200)]
    public string? Hint { get; set; }

    public bool IsRoleSpecific { get; set; }

    public byte SortOrder { get; set; }
}
