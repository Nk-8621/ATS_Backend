using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ats.Api.Logic.DTO
{
    public  class ScreeningResponseDto
    {
        public int ApplicationId { get; set; }

        public int CandidateId { get; set; }

        public string CandidateName { get; set; } = null!;

        public string Phone { get; set; } = null!;

        public int RequisitionId { get; set; }

        public string ReqCode { get; set; } = null!;

 
        public string? RecruiterName { get; set; }

        public int? RecruiterUserId { get; set; }

        public string CallStatus { get; set; } = null!;

        public string ScreeningStatus { get; set; } = null!;

        public string? Remark { get; set; } =null;

        public DateTime? CallbackAt { get; set; }


    }
}
