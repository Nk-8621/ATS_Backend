using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

[Table("AuditLog")]
public partial class AuditLog
{
    [Key]
    public long AuditId { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string EntityName { get; set; } = null!;

    public int EntityId { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string Action { get; set; } = null!;

    [StringLength(1000)]
    public string? Summary { get; set; }

    public int ChangedBy { get; set; }

    public DateTime ChangedOn { get; set; }
}
