using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ats.Api.Logic.DTO
{
    public class UpdateScreeningRequestDto
    {
        [Required]
        public int ApplicationId { get; set; }

        [Required]
        public byte CallStatusId { get; set; }

        [Required]
        public byte ScreeningStatusId { get; set; }

        [StringLength(1000)]
        public string? Remark { get; set; }

        /// <summary>When to call back (India time). Used only with the "Call back" call status; cleared otherwise.</summary>
        public DateTime? CallbackAt { get; set; }
    }
}
