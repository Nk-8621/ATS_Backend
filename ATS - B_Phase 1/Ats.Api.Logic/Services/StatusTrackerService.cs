
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.DTO;
using Ats.Api.Repository;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Logic.Services
{
    public class StatusTrackerService : IStatusTracker
    {
        private readonly IApplicationDbContext _context;

        public StatusTrackerService(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<StatusTrackerDto>> GetStatusProfile( int requisitionId,CancellationToken ct)
        {
            var requisition = await _context.Requisitions
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    r => r.RequisitionId == requisitionId, ct);

            if (requisition == null)
            {
                throw new KeyNotFoundException(   "The requisition was not found.");
            }

            var applications = await _context.CandidateApplications
                .AsNoTracking()
                .Include(a => a.Candidate)
                .Include(a => a.CallStatus)
                .Include(a => a.ScreeningStatus)
                .Include(a => a.PipelineStage)
                .Include(a => a.Interviews)
                .Where(a =>
                    a.RequisitionId == requisitionId &&
                    a.IsActive)
                .OrderByDescending(a => a.ApplicationId)
                .ToListAsync(ct);
            var screeningCount = applications.Count(a => a.ScreeningStatus != null && !string.Equals( a.ScreeningStatus.Name, "Pending", StringComparison.OrdinalIgnoreCase));

            var callingCount = applications.Count(a => a.CallStatus != null && !string.Equals( a.CallStatus.Name,"Not Called",StringComparison.OrdinalIgnoreCase));

            var scheduledCount = applications.Count(a =>a.PipelineStage != null && !string.Equals( a.PipelineStage.Name,  "Shortlisted",StringComparison.OrdinalIgnoreCase) 
                && !string.Equals(a.PipelineStage.Name, "Rejected", StringComparison.OrdinalIgnoreCase));

            var selectedCount = applications.Count(a => new[] { "Selected", "Offered", "Joined" }.Contains(a.PipelineStage?.Name, StringComparer.OrdinalIgnoreCase));

            var offeredCount = applications.Count(a => new[] { "Offered", "Joined" }.Contains(a.PipelineStage?.Name, StringComparer.OrdinalIgnoreCase));

            var result = applications.Select(a => new StatusTrackerDto
            {
                RequisitionId = requisition.RequisitionId,
                ReqCode = requisition.ReqCode,
                JobTitle = requisition.Title,

                ApplicationId = a.ApplicationId,
                CandidateId = a.CandidateId,
                CandidateName = a.Candidate?.FullName ?? string.Empty,

                CallStatus = a.CallStatus?.Name ?? "Not Called",
                ScreeningStatus = a.ScreeningStatus?.Name ?? "Pending",

                InterviewStage = a.PipelineStage?.Name ?? string.Empty,
                OverallStatus = a.PipelineStage?.Name ?? "Not Started",

                ScreeningCount = screeningCount,
                CallingCount = callingCount,
                ScheduledCount = scheduledCount,
                SelectedCount = selectedCount,
                OfferedCount = offeredCount

            }).ToList();

            return result;
        }
    }
}
