
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ats.Api.Repository.Models;

[Table("CallStatuses")]
public partial class CallStatuses
{
    [Key]
    public byte CallStatusId { get; set; }

    [StringLength(30)]
    public string Name { get; set; } = null!;

    public bool CountsAsCalled { get; set; }

    public bool CountsAsConnected { get; set; }

    public byte SortOrder { get; set; }

    public virtual ICollection<CandidateApplication> CandidateApplications { get; set; }
        = new List<CandidateApplication>();
}
