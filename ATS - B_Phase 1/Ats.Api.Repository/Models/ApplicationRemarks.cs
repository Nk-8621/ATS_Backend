
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

[Table("ApplicationRemarks")]
public partial class ApplicationRemark
{
    [Key]
    public int RemarkId { get; set; }

    public int ApplicationId { get; set; }

    [Required]
    [StringLength(1000)]
    public string RemarkText { get; set; } = null!;

    public int CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    [ForeignKey(nameof(ApplicationId))]
    public virtual CandidateApplication CandidateApplication { get; set; } = null!;

    [ForeignKey(nameof(CreatedBy))]
    public virtual User CreatedByUser { get; set; } = null!;
}
