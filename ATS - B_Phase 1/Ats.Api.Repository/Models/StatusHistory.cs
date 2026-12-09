
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ats.Api.Repository.Models;

[Table("StatusHistory")]
public partial class StatusHistory
{
    [Key]
    public long HistoryId { get; set; }

    public int ApplicationId { get; set; }

    [Required]
    [StringLength(10)]
    [Column(TypeName = "varchar(10)")]
    public string FieldName { get; set; } = null!;

    [StringLength(30)]
    [Column(TypeName = "varchar(30)")]
    public string? OldValue { get; set; }

    [Required]
    [StringLength(30)]
    [Column(TypeName = "varchar(30)")]
    public string NewValue { get; set; } = null!;

    [Column(TypeName = "date")]
    public DateTime ActionDate { get; set; }

    public int ChangedBy { get; set; }

    [Column(TypeName = "datetime2(0)")]
    public DateTime ChangedOn { get; set; }

    [ForeignKey(nameof(ApplicationId))]
    public virtual CandidateApplication CandidateApplication { get; set; } = null!;

    [ForeignKey(nameof(ChangedBy))]
    public virtual User ChangedByUser { get; set; } = null!;
}
