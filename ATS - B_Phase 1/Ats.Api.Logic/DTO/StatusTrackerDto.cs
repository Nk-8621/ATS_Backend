using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ats.Api.Logic.DTO
{
    public class StatusTrackerDto
    {
        public int RequisitionId { get; set; }
        public string ReqCode { get; set; } = null;
        public string JobTitle { get; set; } = null;

        public int ApplicationId { get; set; }
        public int CandidateId { get; set; }
        public string CandidateName { get; set; } = null!;
        public string CallStatus { get; set; } = null;
        public string ScreeningStatus { get; set; } = null;
        public string? InterviewStage { get; set; }
        public string OverallStatus { get; set; } = null;
        public int ScreeningCount { get; set; }
        public int CallingCount { get; set; }
        public int ScheduledCount { get; set; }
        public int SelectedCount { get; set; }
        public int OfferedCount { get; set; }



    }
}
