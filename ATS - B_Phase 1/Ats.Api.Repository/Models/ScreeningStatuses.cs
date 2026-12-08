
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

[Table("ScreeningStatuses")]
[Index(nameof(Name), IsUnique = true, Name = "UQ_ScreeningStatuses_Name")]
public partial class ScreeningStatus
{
    [Key]
    public byte ScreeningStatusId { get; set; }

    [Required]
    [StringLength(30)]
    public string Name { get; set; } = null!;

    public byte SortOrder { get; set; }

    public virtual ICollection<CandidateApplication> CandidateApplications { get; set; }
        = new List<CandidateApplication>();
}
