
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

[Table("PipelineStages")]
[Index(nameof(Name), IsUnique = true, Name = "UQ_PipelineStages_Name")]
public partial class PipelineStage
{
    [Key]
    public byte StageId { get; set; }

    [Required]
    [StringLength(30)]
    public string Name { get; set; } = null!;

    public byte SortOrder { get; set; }

    public bool IsInterviewRound { get; set; }

    public bool IsTerminal { get; set; }

    public virtual ICollection<CandidateApplication> CandidateApplications { get; set; }
        = new List<CandidateApplication>();
}
