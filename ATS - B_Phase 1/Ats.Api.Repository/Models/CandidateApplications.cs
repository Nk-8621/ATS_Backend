
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

[Table("CandidateApplications")]
[Index(nameof(CandidateId), nameof(RequisitionId), IsUnique = true,
    Name = "UQ_Applications_CandidateRequisition")]
public partial class CandidateApplication
{
    [Key]
    public int ApplicationId { get; set; }

    public int CandidateId { get; set; }

    public int RequisitionId { get; set; }

    public byte CallStatusId { get; set; }

    [Column(TypeName = "date")]
    public DateTime? CallDate { get; set; }

    public byte ScreeningStatusId { get; set; }

    public byte? StageId { get; set; }

    public bool IsActive { get; set; }

    public int CreatedBy { get; set; }

    [Column(TypeName = "datetime2(0)")]
    public DateTime CreatedOn { get; set; }

    public int? ModifiedBy { get; set; }

    [Column(TypeName = "datetime2(0)")]
    public DateTime? ModifiedOn { get; set; }

   
    [ForeignKey(nameof(CandidateId))]
    public virtual Candidate Candidate { get; set; } = null!;

  
    [ForeignKey(nameof(RequisitionId))]
    public virtual Requisition Requisition { get; set; } = null!;

   
    [ForeignKey(nameof(CallStatusId))]
    public virtual CallStatuses CallStatus { get; set; } = null!;

   
    [ForeignKey(nameof(ScreeningStatusId))]
    public virtual ScreeningStatus ScreeningStatus { get; set; } = null!;

    [ForeignKey(nameof(StageId))]
    public virtual PipelineStage? PipelineStage { get; set; }

    [ForeignKey(nameof(CreatedBy))]
    public virtual User CreatedByUser { get; set; } = null!;

    [ForeignKey(nameof(ModifiedBy))]
    public virtual User? ModifiedByUser { get; set; }
}
