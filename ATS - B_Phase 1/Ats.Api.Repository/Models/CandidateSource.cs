using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ats.Api.Repository.Models;

/// <summary>Where a candidate came from (Manual upload, Naukri, LinkedIn...). Lookup values from 02_reference_data.sql.</summary>
[Table("CandidateSources")]
public partial class CandidateSource
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public byte SourceId { get; set; }

    [StringLength(30)]
    public string Name { get; set; } = null!;

    public byte SortOrder { get; set; }
}
