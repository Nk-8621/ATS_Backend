using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.CustomExceptions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Helpers;
using Ats.Api.Repository;
using Ats.Api.Repository.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ats.Api.Logic.Services
{
    public class ScreeningCallingService : IScrenningCalling
    {
        private readonly IApplicationDbContext _context;
        private readonly ILogger<ScreeningCallingService> _log;

        public ScreeningCallingService( IApplicationDbContext context,ILogger<ScreeningCallingService> log)
        {
            _context = context;
            _log = log;
        }
        public async Task<List<ScreeningResponseDto>> GetScrenningDetailsAsync(int? requisitionId, int? recruiterUserId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            if (!me.IsRecruiter && !me.IsHrManager)
            {
                throw new ForbiddenException(
                    "You are not authorized to view screening details.");
            }
            var query = _context.CandidateApplications
                .AsNoTracking()
                .Where(a =>a.IsActive && !a.Requisition.IsDeleted);
            if (me.IsRecruiter)
            {
                query = query.Where(a => a.Requisition.RecruiterUserId == me.UserId);
            }         
            if (me.IsHrManager && recruiterUserId.HasValue)
            {
                query = query.Where(a => a.Requisition.RecruiterUserId == recruiterUserId.Value);
            }
            if (requisitionId.HasValue)
            {
                query = query.Where(a => a.RequisitionId == requisitionId.Value);
            }
            var result = await query.OrderBy(a => a.ApplicationId).Select(a => new ScreeningResponseDto
                {
                    ApplicationId = a.ApplicationId,
                    CandidateId = a.CandidateId,
                    CandidateName = a.Candidate.FullName,
                    Phone = a.Candidate.Mobile,
                    RequisitionId = a.RequisitionId,
                    ReqCode = a.Requisition.ReqCode,
                    RecruiterUserId = a.Requisition.RecruiterUserId,
                    RecruiterName = a.Requisition.Recruiter.FullName,
                    CallStatus = a.CallStatus.Name,
                    ScreeningStatus = a.ScreeningStatus.Name,
                    CallbackAt = a.CallbackAt,
                    Remark = _context.ApplicationRemarks
                        .Where(r => r.ApplicationId == a.ApplicationId)
                        .OrderByDescending(r => r.CreatedOn)
                        .ThenByDescending(r => r.RemarkId)
                        .Select(r => r.RemarkText)
                        .FirstOrDefault()
                })
                .ToListAsync(ct);

            _log.LogInformation(
                "Screening details retrieved by user {UserId}. Count: {Count}",
                me.UserId,
                result.Count);

            return result;
        }
        public async Task<bool> UpdateScrenningAsync(
            UpdateScreeningRequestDto request,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            var me = CurrentUserContextHelper.GetRequiredUser();

            if (!me.IsRecruiter && !me.IsHrManager)
                throw new ForbiddenException(
                    "You are not authorized to update screening details.");

            if (request.ApplicationId <= 0)
                throw new ArgumentException("Invalid ApplicationId.");

            var newCallStatus = await _context.CallStatuses
                .FirstOrDefaultAsync(
                    s => s.CallStatusId == request.CallStatusId, ct);

            if (newCallStatus == null)
                throw new ArgumentException("Invalid CallStatusId.");

            var newScreeningStatus = await _context.ScreeningStatuses
                .FirstOrDefaultAsync(
                    s => s.ScreeningStatusId == request.ScreeningStatusId, ct);

            if (newScreeningStatus == null)
                throw new ArgumentException("Invalid ScreeningStatusId.");

            byte? newStageId = null;

            if (request.ScreeningStatusId == 1)
            {
                newStageId = null;
            }
            else if (request.ScreeningStatusId == 2)
            {
                newStageId = 1;
            }
            else if (request.ScreeningStatusId == 3)
            {
                // Rejected at screening goes with the Rejected stage (CK_Applications_StageByScreening).
                newStageId = PipelineIds.StageRejected;
            }
            else
            {
                throw new ArgumentException("Invalid ScreeningStatusId.");
            }

            var application = await _context.CandidateApplications
               .AsTracking()
                .Include(a => a.Requisition)
                .Include(a => a.CallStatus)
                .Include(a => a.ScreeningStatus)
                .Include(a => a.PipelineStage)
                .FirstOrDefaultAsync(a =>
                    a.ApplicationId == request.ApplicationId &&
                    a.IsActive &&
                    !a.Requisition.IsDeleted, ct);

            if (application == null)
                throw new DataNotFoundException(
                    "The application was not found.");
            if (me.IsRecruiter &&
                application.Requisition.RecruiterUserId != me.UserId)
            {
                throw new DataNotFoundException(
                    "The application was not found.");
            }
            PipelineStage? newStage = null;

            if (newStageId.HasValue)
            {
                newStage = await _context.PipelineStages
                    .FirstOrDefaultAsync(
                        s => s.StageId == newStageId.Value, ct);

                if (newStage == null)
                    throw new DataNotFoundException(
                        "The mapped pipeline stage was not found.");
            }

            var now = DateTime.Now;
            var utcNow = DateTime.UtcNow; // stored times are UTC, like the database defaults

            await using var transaction =
                await _context.Database.BeginTransactionAsync(ct);

            if (application.CallStatusId != request.CallStatusId)
            {
                _context.StatusHistories.Add(new StatusHistory
                {
                    ApplicationId = application.ApplicationId,
                    FieldName = "Call",
                    OldValue = application.CallStatus.Name,
                    NewValue = newCallStatus.Name,
                    ActionDate = now.Date,
                    ChangedBy = me.UserId,
                    ChangedOn = utcNow
                });

                application.CallStatusId = request.CallStatusId;

                if (request.CallStatusId != 1)
                {
                    application.CallDate = DateOnly.FromDateTime(now);
                }
            }
            // The stage follows the screening decision only when the decision changes, so logging a call for a
            // candidate already in the interview pipeline does not send them back to Shortlisted.
            var screeningChanged = application.ScreeningStatusId != request.ScreeningStatusId;
            if (application.ScreeningStatusId != request.ScreeningStatusId)
            {
                _context.StatusHistories.Add(new StatusHistory
                {
                    ApplicationId = application.ApplicationId,
                    FieldName = "Screening",
                    OldValue = application.ScreeningStatus.Name,
                    NewValue = newScreeningStatus.Name,
                    ActionDate = now.Date,
                    ChangedBy = me.UserId,
                    ChangedOn = utcNow
                });

                application.ScreeningStatusId = request.ScreeningStatusId;
            }

            if (screeningChanged && application.StageId != newStageId)
            {
                _context.StatusHistories.Add(new StatusHistory
                {
                    ApplicationId = application.ApplicationId,
                    FieldName = "Stage",
                    OldValue = application.PipelineStage?.Name,
                    NewValue = newStage?.Name ?? "None",
                    ActionDate = now.Date,
                    ChangedBy = me.UserId,
                    ChangedOn = utcNow
                });

                application.StageId = newStageId;
            }
            if (string.IsNullOrWhiteSpace(request.Remark))
            {
               
                var existingRemarks = _context.ApplicationRemarks
                    .Where(r => r.ApplicationId == application.ApplicationId);

                _context.ApplicationRemarks.RemoveRange(existingRemarks);
            }
            else
            {
                
                _context.ApplicationRemarks.Add(new ApplicationRemark
                {
                    ApplicationId = application.ApplicationId,
                    RemarkText = request.Remark.Trim(),
                    CreatedBy = me.UserId,
                    CreatedOn = utcNow
                });
            }

            // Call back (CallStatusId 4) keeps the requested callback time; any other call status clears it.
            if (request.CallStatusId == 4 && request.CallbackAt is not null && request.CallbackAt <= now)
                throw new ArgumentException("Choose a callback time in the future.");
            application.CallbackAt = request.CallStatusId == 4 ? request.CallbackAt : null;

            application.ModifiedBy = me.UserId;
            application.ModifiedOn = utcNow;
            await _context.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);

            _log.LogInformation(
                "Screening application {ApplicationId} updated by user {UserId}",
                application.ApplicationId,
                me.UserId);

            return true;
        }

    }
}
