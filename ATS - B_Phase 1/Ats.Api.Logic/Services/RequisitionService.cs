using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.CustomExceptions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Helpers;
using Ats.Api.Logic.Requests;
using Ats.Api.Repository;
using Ats.Api.Repository.Models;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ats.Api.Logic.Services
{
    /// <summary>
    /// Business rules for requisitions:
    /// - Recruiters see and change only their own requisitions; the HR Manager sees all.
    /// - A recruiter's new requisition is assigned to themselves; the HR Manager must choose an active recruiter.
    /// - Only the HR Manager can reassign a requisition.
    /// - Another recruiter's requisition answers 404, so IDs of other people's work are not revealed.
    /// - Every create, status change and reassign writes an AuditLog row in the same transaction.
    /// - Start date = the day it is created; End date = the day it is Closed (cleared if reopened).
    /// </summary>
    public sealed class RequisitionService : IRequisitionService
    {
        private readonly IApplicationDbContext _context;
        private readonly ILogger<RequisitionService> _log;
        private readonly IMapper _mapper;

        public RequisitionService(
            IApplicationDbContext context,
            ILogger<RequisitionService> log,
            IMapper mapper)
        {
            _context = context;
            _log = log;
            _mapper = mapper;
        }

        public async Task<List<RequisitionDto>> GetRequisitionsAsync(int? recruiterUserId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var filterUserId = me.IsHrManager ? recruiterUserId : me.UserId;

            var requisitions = await _context.Requisitions
                .Include(r => r.Recruiter)
                .Where(r => !r.IsDeleted && (filterUserId == null || r.RecruiterUserId == filterUserId))
                .OrderByDescending(r => r.RequisitionId)
                .ToListAsync(ct);

            var list = _mapper.Map<List<RequisitionDto>>(requisitions);
            await AddCountsAsync(list, ct);
            return list;
        }

        public async Task<RequisitionDto> GetRequisitionAsync(int requisitionId, CancellationToken ct)
        {
            var requisition = await GetVisibleRequisitionAsync(requisitionId, ct);
            var dto = _mapper.Map<RequisitionDto>(requisition);
            await AddCountsAsync([dto], ct);
            return dto;
        }

        /// <summary>
        /// Fills JD presence and candidate counts (profiles, in interview, offers, filled) for the list screen.
        /// Counts use active applications only; one query each for the applications and the JDs.
        /// </summary>
        private async Task AddCountsAsync(List<RequisitionDto> list, CancellationToken ct)
        {
            if (list.Count == 0) return;
            var ids = list.Select(r => r.RequisitionId).ToList();

            var counts = await _context.CandidateApplications
                .Where(a => a.IsActive && ids.Contains(a.RequisitionId))
                .GroupBy(a => a.RequisitionId)
                .Select(g => new
                {
                    RequisitionId = g.Key,
                    Profiles = g.Count(),
                    InInterview = g.Count(a => (a.StageId >= PipelineIds.StageInterviewScheduled && a.StageId <= PipelineIds.StageHrRound)
                        || (a.StageId >= PipelineIds.FirstClientStage && a.StageId <= PipelineIds.LastClientStage)),
                    Offers = g.Count(a => a.StageId >= PipelineIds.StageSelected && a.StageId <= PipelineIds.StageJoined),
                    Filled = g.Count(a => a.StageId == PipelineIds.StageJoined)
                })
                .ToDictionaryAsync(x => x.RequisitionId, ct);

            var withJd = (await _context.JobDescriptions
                .Where(j => ids.Contains(j.RequisitionId))
                .Select(j => j.RequisitionId)
                .ToListAsync(ct)).ToHashSet();

            foreach (var r in list)
            {
                r.HasJd = withJd.Contains(r.RequisitionId);
                if (counts.TryGetValue(r.RequisitionId, out var c))
                {
                    r.Profiles = c.Profiles;
                    r.InInterview = c.InInterview;
                    r.Offers = c.Offers;
                    r.Filled = c.Filled;
                }
            }
        }

        public async Task<RequisitionDto> CreateRequisitionAsync(CreateRequisitionRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            if (request is null)
            {
                throw new ValidationFailedException(new Dictionary<string, string[]>(), "The request body is missing or not valid JSON.");
            }

            var errors = new ValidationErrors();
            var title = request.Title?.Trim() ?? string.Empty;
            var location = request.Location?.Trim() ?? string.Empty;

            if (title.Length == 0) errors.Add("title", "Enter the role name.");
            else if (title.Length > RequisitionLimits.TitleMax) errors.Add("title", $"Keep the role name under {RequisitionLimits.TitleMax} characters.");
            else if (TextRules.Problem(title, TextKind.Text) is { } titleProblem) errors.Add("title", titleProblem);

            if (location.Length == 0) errors.Add("location", "Enter the location.");
            else if (location.Length > RequisitionLimits.LocationMax) errors.Add("location", $"Keep the location under {RequisitionLimits.LocationMax} characters.");
            else if (TextRules.Problem(location, TextKind.Location) is { } locationProblem) errors.Add("location", locationProblem);

            if (request.Openings is null) errors.Add("openings", "Enter the number of openings.");
            else if (request.Openings < RequisitionLimits.OpeningsMin || request.Openings > RequisitionLimits.OpeningsMax)
                errors.Add("openings", $"Openings must be between {RequisitionLimits.OpeningsMin} and {RequisitionLimits.OpeningsMax}.");

            int recruiterUserId;
            if (me.IsHrManager)
            {
                if (request.RecruiterUserId is null)
                {
                    errors.Add("recruiterUserId", "Choose the recruiter for this requisition.");
                    recruiterUserId = 0;
                }
                else
                {
                    recruiterUserId = request.RecruiterUserId.Value;
                    if (!await IsActiveRecruiterAsync(recruiterUserId, ct))
                    {
                        errors.Add("recruiterUserId", "Choose an active recruiter.");
                    }
                }
            }
            else
            {
                if (request.RecruiterUserId is not null && request.RecruiterUserId != me.UserId)
                {
                    throw new ForbiddenException("Recruiters can only create requisitions for themselves.");
                }
                recruiterUserId = me.UserId;
            }

            errors.ThrowIfAny();

            var requisition = new Requisition
            {
                Title = title,
                Location = location,
                Openings = (short)request.Openings!.Value,
                Status = RequisitionStatus.Open,
                RecruiterUserId = recruiterUserId,
                HireType = HireTypes.Internal,
                IsDeleted = false,
                CreatedBy = me.UserId,
                StartDate = AppClock.Today
            };

            await using (var transaction = await _context.Database.BeginTransactionIfNoneAsync(ct))
            {
                _context.Requisitions.Add(requisition);
                await _context.SaveChangesAsync(ct); // RequisitionId, ReqCode and CreatedOn come back from the database

                AddAudit(requisition.RequisitionId, AuditActions.Create,
                    $"{requisition.ReqCode} created: {title}, {location}, {requisition.Openings} opening(s)", me.UserId);
                await _context.SaveChangesAsync(ct);

                if (transaction is not null) await transaction.CommitAsync(ct);
            }

            _log.LogInformation("Requisition {ReqCode} created by user {UserId} for recruiter {RecruiterUserId}",
                requisition.ReqCode, me.UserId, recruiterUserId);
            return await GetRequisitionAsync(requisition.RequisitionId, ct);
        }

        public async Task<RequisitionDto> UpdateStatusAsync(int requisitionId, UpdateRequisitionStatusRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var status = request?.Status?.Trim();
            var match = RequisitionStatus.All.FirstOrDefault(s => string.Equals(s, status, StringComparison.OrdinalIgnoreCase));
            if (match is null)
            {
                var errors = new ValidationErrors();
                errors.Add("status", $"Status must be one of: {string.Join(", ", RequisitionStatus.All)}.");
                errors.ThrowIfAny();
            }

            var requisition = await GetVisibleRequisitionAsync(requisitionId, ct, track: true);
            if (requisition.Status == match)
            {
                return await GetRequisitionAsync(requisitionId, ct);
            }

            var oldStatus = requisition.Status;
            requisition.Status = match!;
            if (match == RequisitionStatus.Closed)
            {
                var today = AppClock.Today;
                requisition.EndDate = today < requisition.StartDate ? requisition.StartDate : today;
            }
            else
            {
                requisition.EndDate = null; // reopened or put on hold
            }
            requisition.ModifiedBy = me.UserId;
            requisition.ModifiedOn = DateTime.UtcNow;
            AddAudit(requisitionId, AuditActions.Update,
                match == RequisitionStatus.Closed ? $"Status set to Closed (ended {requisition.EndDate:yyyy-MM-dd})" : $"Status set to {match}",
                me.UserId);
            await _context.SaveChangesAsync(ct); // one SaveChanges = one transaction

            _log.LogInformation("Requisition {ReqCode} status {Old} -> {New} by user {UserId}",
                requisition.ReqCode, oldStatus, match, me.UserId);
            return await GetRequisitionAsync(requisitionId, ct);
        }

        public async Task<RequisitionDto> AssignRecruiterAsync(int requisitionId, AssignRecruiterRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            if (!me.IsHrManager)
            {
                throw new ForbiddenException("Only the HR Manager can reassign a requisition.");
            }

            var errors = new ValidationErrors();
            if (request?.RecruiterUserId is null)
            {
                errors.Add("recruiterUserId", "Choose the recruiter.");
            }
            else if (!await IsActiveRecruiterAsync(request.RecruiterUserId.Value, ct))
            {
                errors.Add("recruiterUserId", "Choose an active recruiter.");
            }
            errors.ThrowIfAny();

            var newRecruiterId = request!.RecruiterUserId!.Value;
            var requisition = await GetVisibleRequisitionAsync(requisitionId, ct, track: true);
            if (requisition.RecruiterUserId == newRecruiterId)
            {
                return await GetRequisitionAsync(requisitionId, ct);
            }

            var oldRecruiterId = requisition.RecruiterUserId;
            requisition.RecruiterUserId = newRecruiterId;
            requisition.ModifiedBy = me.UserId;
            requisition.ModifiedOn = DateTime.UtcNow;
            AddAudit(requisitionId, AuditActions.Update, $"Recruiter set to user {newRecruiterId}", me.UserId);
            await _context.SaveChangesAsync(ct);

            _log.LogInformation("Requisition {ReqCode} reassigned {Old} -> {New} by user {UserId}",
                requisition.ReqCode, oldRecruiterId, newRecruiterId, me.UserId);
            return await GetRequisitionAsync(requisitionId, ct);
        }

        public async Task<RequisitionDto> UpdateRequisitionAsync(int requisitionId, UpdateRequisitionRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            if (request is null)
            {
                throw new ValidationFailedException(new Dictionary<string, string[]>(), "The request body is missing or not valid JSON.");
            }

            var errors = new ValidationErrors();
            var title = request.Title?.Trim() ?? string.Empty;
            var location = request.Location?.Trim() ?? string.Empty;
            if (title.Length == 0) errors.Add("title", "Enter the role name.");
            else if (title.Length > RequisitionLimits.TitleMax) errors.Add("title", $"Keep the role name under {RequisitionLimits.TitleMax} characters.");
            else if (TextRules.Problem(title, TextKind.Text) is { } titleProblem) errors.Add("title", titleProblem);
            if (location.Length == 0) errors.Add("location", "Enter the location.");
            else if (location.Length > RequisitionLimits.LocationMax) errors.Add("location", $"Keep the location under {RequisitionLimits.LocationMax} characters.");
            else if (TextRules.Problem(location, TextKind.Location) is { } locationProblem) errors.Add("location", locationProblem);
            if (request.Openings is null) errors.Add("openings", "Enter the number of openings.");
            else if (request.Openings < RequisitionLimits.OpeningsMin || request.Openings > RequisitionLimits.OpeningsMax)
                errors.Add("openings", $"Openings must be between {RequisitionLimits.OpeningsMin} and {RequisitionLimits.OpeningsMax}.");

            var requisition = await GetVisibleRequisitionAsync(requisitionId, ct, track: true);
            if (requisition.Status == RequisitionStatus.Closed) errors.Add("status", "A closed requisition cannot be edited. Reopen it first.");
            if (request.Openings is not null && !errors.HasErrors)
            {
                var joined = await _context.CandidateApplications.CountAsync(a => a.RequisitionId == requisitionId && a.IsActive && a.StageId == PipelineIds.StageJoined, ct);
                if (request.Openings < joined) errors.Add("openings", $"{joined} candidate(s) already joined. Openings cannot be fewer.");
            }
            errors.ThrowIfAny();

            var changes = new List<string>();
            if (requisition.Title != title) changes.Add($"role \"{requisition.Title}\" → \"{title}\"");
            if (requisition.Location != location) changes.Add($"location {requisition.Location} → {location}");
            if (requisition.Openings != request.Openings) changes.Add($"openings {requisition.Openings} → {request.Openings}");
            if (changes.Count == 0)
            {
                return await GetRequisitionAsync(requisitionId, ct);
            }

            requisition.Title = title;
            requisition.Location = location;
            requisition.Openings = (short)request.Openings!.Value;
            requisition.ModifiedBy = me.UserId;
            requisition.ModifiedOn = DateTime.UtcNow;
            AddAudit(requisitionId, AuditActions.Update, "Edited: " + string.Join("; ", changes), me.UserId);
            await _context.SaveChangesAsync(ct);

            _log.LogInformation("Requisition {ReqCode} edited by user {UserId}", requisition.ReqCode, me.UserId);
            return await GetRequisitionAsync(requisitionId, ct);
        }

        public async Task<List<TimelineItemDto>> GetTimelineAsync(int requisitionId, CancellationToken ct)
        {
            await GetVisibleRequisitionAsync(requisitionId, ct);
            var jdIds = await _context.JobDescriptions.Where(j => j.RequisitionId == requisitionId).Select(j => j.JobDescriptionId).ToListAsync(ct);
            var candidateIds = await _context.CandidateApplications.Where(a => a.RequisitionId == requisitionId).Select(a => a.CandidateId).ToListAsync(ct);

            var rows = await _context.AuditLogs
                .Where(l => (l.EntityName == AuditActions.EntityRequisition && l.EntityId == requisitionId)
                         || (l.EntityName == AuditActions.EntityJobDescription && jdIds.Contains(l.EntityId))
                         || (l.EntityName == AuditActions.EntityCandidate && candidateIds.Contains(l.EntityId)))
                .OrderByDescending(l => l.ChangedOn).ThenByDescending(l => l.AuditId)
                .Take(200)
                .Join(_context.Users, l => l.ChangedBy, u => u.UserId, (l, u) => new TimelineItemDto
                {
                    Area = l.EntityName,
                    Action = l.Action,
                    Summary = l.Summary ?? string.Empty,
                    ChangedByName = u.FullName,
                    ChangedOn = l.ChangedOn
                })
                .ToListAsync(ct);
            return rows;
        }

        private async Task<Requisition> GetVisibleRequisitionAsync(int requisitionId, CancellationToken ct, bool track = false)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            // Tracked loads (for updates) skip the Recruiter navigation so changing RecruiterUserId is not
            // confused by an already-loaded recruiter; read-only loads include it for RecruiterName.
            IQueryable<Requisition> query = track
                ? _context.Requisitions.AsTracking()
                : _context.Requisitions.Include(r => r.Recruiter);

            var requisition = await query.FirstOrDefaultAsync(r => r.RequisitionId == requisitionId && !r.IsDeleted, ct);
            if (requisition is null || (me.IsRecruiter && requisition.RecruiterUserId != me.UserId))
            {
                throw new DataNotFoundException("The requisition was not found.");
            }
            return requisition;
        }

        private Task<bool> IsActiveRecruiterAsync(int userId, CancellationToken ct) =>
            _context.Users.AnyAsync(u => u.UserId == userId && u.IsActive && u.Role.RoleCode == RoleCodes.Recruiter, ct);

        private void AddAudit(int requisitionId, string action, string summary, int changedBy)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                EntityName = AuditActions.EntityRequisition,
                EntityId = requisitionId,
                Action = action,
                Summary = summary.Length > 1000 ? summary[..1000] : summary,
                ChangedBy = changedBy
            });
        }
    }
}
