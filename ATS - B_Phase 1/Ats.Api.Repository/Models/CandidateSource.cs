
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

[Table("CandidateSources")]
[Index(nameof(Name), IsUnique = true, Name = "UQ_CandidateSources_Name")]
public partial class CandidateSource
{
    [Key]
    public byte SourceId { get; set; }

    [Required]
    [StringLength(30)]
    public string Name { get; set; } = null!;

    public byte SortOrder { get; set; }

    

    public virtual ICollection<Candidate> Candidates { get; set; }
        = new List<Candidate>();
}
