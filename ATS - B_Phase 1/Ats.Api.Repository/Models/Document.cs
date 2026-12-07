using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

/// <summary>
/// An uploaded file. The file itself is on disk (FileStorage:RootPath/{DocType}/{StoredFileName});
/// this row keeps its details. Owner is a Requisition (DocType JD) or a Candidate (Resume, PAN).
/// </summary>
[Table("Documents")]
public partial class Document
{
    [Key]
    public int DocumentId { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string OwnerType { get; set; } = null!;

    public int OwnerId { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string DocType { get; set; } = null!;

    [StringLength(255)]
    public string OriginalFileName { get; set; } = null!;

    [StringLength(100)]
    public string StoredFileName { get; set; } = null!;

    [StringLength(100)]
    [Unicode(false)]
    public string ContentType { get; set; } = null!;

    public int SizeBytes { get; set; }

    public bool IsDeleted { get; set; }

    public int UploadedBy { get; set; }

    public DateTime UploadedOn { get; set; }
}
