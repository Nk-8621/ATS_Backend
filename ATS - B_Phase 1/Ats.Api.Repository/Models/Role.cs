using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository.Models;

[Table("Roles")]
public partial class Role
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public byte RoleId { get; set; }

    [StringLength(30)]
    [Unicode(false)]
    public string RoleCode { get; set; } = null!;

    [StringLength(50)]
    public string RoleName { get; set; } = null!;
}
