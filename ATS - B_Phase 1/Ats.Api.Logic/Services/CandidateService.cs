
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.CustomExceptions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Helpers;
using Ats.Api.Logic.Responses;
using Ats.Api.Repository;
using Ats.Api.Repository.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ats.Api.Logic.Services
{
    public sealed class CandidateService : ICandidateService
    {
        private readonly IApplicationDbContext _context;
        private readonly ILogger<CandidateService> _log;

        public CandidateService(IApplicationDbContext context, ILogger<CandidateService> log)
        {
            _context = context;
            _log = log;
        }

        public async Task<List<CandidateListItemDto>> GetCandidatesAsync(int? requisitionId, int? recruiterUserId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var query = VisibleForList(me);

            if (me.IsHrManager && recruiterUserId is not null)
                query = query.Where(a => a.Requisition.RecruiterUserId == recruiterUserId);

            if (requisitionId is not null)
                query = query.Where(a => a.RequisitionId == requisitionId);

            return await Project(query.OrderByDescending(a => a.CreatedOn).ThenBy(a => a.ApplicationId)).ToListAsync(ct);
        }

        public async Task<CandidateListItemDto> MarkKekaPushedAsync(int applicationId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var application = await Visible(me).AsTracking().Include(a => a.Candidate)
                .FirstOrDefaultAsync(a => a.ApplicationId == applicationId, ct)
                ?? throw new DataNotFoundException("The candidate was not found.");

            if (application.StageId is not (PipelineIds.StageOffered or PipelineIds.StageJoined))
            {
                var errors = new ValidationErrors();
                errors.Add("stage", "Only offered or joined candidates can be marked as entered in KEKA.");
                errors.ThrowIfAny();
            }

            if (application.KekaPushedOn is null)
            {
                application.KekaPushedOn = DateTime.UtcNow;
                application.KekaPushedBy = me.UserId;
                application.ModifiedBy = me.UserId;
                application.ModifiedOn = DateTime.UtcNow;

                _context.AuditLogs.Add(new AuditLog
                {
                    EntityName = AuditActions.EntityCandidate,
                    EntityId = application.CandidateId,
                    Action = AuditActions.Update,
                    Summary = $"{application.Candidate.FullName} marked as entered in KEKA",
                    ChangedBy = me.UserId
                });

                await _context.SaveChangesAsync(ct);

                _log.LogInformation("Application {ApplicationId} marked as pushed to KEKA by user {UserId}", applicationId, me.UserId);
            }

            return await Project(_context.CandidateApplications.Where(a => a.ApplicationId == applicationId)).FirstAsync(ct);
        }

        public async Task<CandidateDetailDto> GetCandidateAsync(int applicationId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();

            var item = await Project(Visible(me).Where(a => a.ApplicationId == applicationId)).FirstOrDefaultAsync(ct)
                ?? throw new DataNotFoundException("The candidate was not found.");

            var extra = await _context.CandidateApplications.AsNoTracking().Where(a => a.ApplicationId == applicationId)
                .Select(a => new { a.Candidate.Qualification, a.Requisition.HireType, a.Requisition.ClientName, a.Requisition.Location, a.Requisition.Status })
                .FirstAsync(ct);

            var docs = await _context.Documents.AsNoTracking()
                .Where(d => d.OwnerType == DocumentOwnerTypes.Candidate && d.OwnerId == item.CandidateId && !d.IsDeleted)
                .OrderByDescending(d => d.UploadedOn)
                .Select(d => new { d.DocumentId, d.DocType, d.OriginalFileName })
                .ToListAsync(ct);

            DocumentDto? Doc(string type) => docs.Where(d => d.DocType == type).Select(d => new DocumentDto { DocumentId = d.DocumentId, FileName = d.OriginalFileName }).FirstOrDefault();

            var dto = new CandidateDetailDto
            {
                Qualification = extra.Qualification,
                HireType = extra.HireType,
                ClientName = extra.ClientName,
                RequisitionLocation = extra.Location,
                RequisitionStatus = extra.Status,
                Resume = Doc(DocumentTypes.Resume),
                Pan = Doc(DocumentTypes.Pan)
            };

            foreach (var prop in typeof(CandidateListItemDto).GetProperties())
                prop.SetValue(dto, prop.GetValue(item));

            return dto;
        }

        public async Task<List<TrackEventDto>> GetTrackAsync(int applicationId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();

            var app = await Visible(me).AsNoTracking()
                .Where(a => a.ApplicationId == applicationId)
                .Select(a => new { a.ApplicationId, a.CandidateId, a.CreatedOn, a.CreatedBy, Source = a.Candidate.Source.Name, a.Requisition.ReqCode, a.KekaPushedOn, a.KekaPushedBy })
                .FirstOrDefaultAsync(ct)
                ?? throw new DataNotFoundException("The candidate was not found.");

            var users = await _context.Users.AsNoTracking().ToDictionaryAsync(u => u.UserId, u => u.FullName, ct);
            string Name(int? id) => id is int i && users.TryGetValue(i, out var n) ? n : string.Empty;

            var events = new List<TrackEventDto>();

            events.Add(new TrackEventDto { Kind = TrackKinds.Profile, Title = $"Profile added to {app.ReqCode}", Details = $"Source: {app.Source}", ByName = Name(app.CreatedBy), At = Local(app.CreatedOn) });

            var audits = await _context.AuditLogs.AsNoTracking()
                .Where(l => l.EntityName == AuditActions.EntityCandidate && l.EntityId == app.CandidateId && l.Action != AuditActions.Create && (l.Summary == null || !l.Summary.EndsWith("entered in KEKA")))
                .Select(l => new { l.Summary, l.ChangedBy, l.ChangedOn }).ToListAsync(ct);

            events.AddRange(audits.Select(l => new TrackEventDto { Kind = TrackKinds.Profile, Title = l.Summary ?? "Profile updated", ByName = Name(l.ChangedBy), At = Local(l.ChangedOn) }));

            var history = await _context.StatusHistories.AsNoTracking().Where(h => h.ApplicationId == applicationId)
                .Select(h => new { h.FieldName, h.OldValue, h.NewValue, h.ChangedBy, h.ChangedOn }).ToListAsync(ct);

            events.AddRange(history.Select(h => new TrackEventDto
            {
                Kind = h.FieldName == HistoryFields.Call ? TrackKinds.Call : h.FieldName == HistoryFields.Screening ? TrackKinds.Screening : TrackKinds.Stage,
                Title = h.FieldName == HistoryFields.Stage ? $"Stage moved to {h.NewValue}" : $"{h.FieldName}: {h.NewValue}",
                Details = string.IsNullOrEmpty(h.OldValue) ? null : $"Was {h.OldValue}",
                ByName = Name(h.ChangedBy),
                At = Local(h.ChangedOn)
            }));

            var remarks = await _context.ApplicationRemarks.AsNoTracking().Where(r => r.ApplicationId == applicationId)
                .Select(r => new { r.RemarkText, r.CreatedBy, r.CreatedOn }).ToListAsync(ct);

            events.AddRange(remarks.Select(r => new TrackEventDto { Kind = TrackKinds.Call, Title = "Remark added", Details = r.RemarkText, ByName = Name(r.CreatedBy), At = Local(r.CreatedOn) }));

            var scores = await _context.AtsScoreRequests.AsNoTracking()
                .Where(r => r.ApplicationId == applicationId && r.CompletedOn != null)
                .Select(r => new { r.Status, r.Score, r.MatchedSkills, r.FailReason, r.RequestedBy, r.CompletedOn }).ToListAsync(ct);

            events.AddRange(scores.Select(r => new TrackEventDto
            {
                Kind = TrackKinds.Ats,
                Title = r.Score is decimal s ? $"ATS score {Math.Round(s)}%" : "ATS score failed",
                Details = r.Score is not null ? Matched(r.MatchedSkills) : r.FailReason,
                ByName = Name(r.RequestedBy),
                At = Local(r.CompletedOn!.Value)
            }));

            var ivEvents = await _context.InterviewEvents.AsNoTracking()
                .Where(e => e.Interview.ApplicationId == applicationId)
                .Select(e => new { e.EventType, e.Details, Round = e.Interview.Stage.Name, e.CreatedBy, e.CreatedOn }).ToListAsync(ct);

            events.AddRange(ivEvents.Select(e => new TrackEventDto
            {
                Kind = TrackKinds.Interview,
                Title = e.EventType switch
                {
                    InterviewEventTypes.Scheduled => $"{e.Round} scheduled",
                    InterviewEventTypes.Rescheduled => $"{e.Round} rescheduled",
                    InterviewEventTypes.Edited => $"{e.Round} details updated",
                    InterviewEventTypes.Cancelled => $"{e.Round} cancelled",
                    InterviewEventTypes.NoShow => $"{e.Round} marked as no-show",
                    _ => $"{e.Round} scorecard"
                },
                Details = e.Details,
                ByName = Name(e.CreatedBy),
                At = Local(e.CreatedOn)
            }));

            var oldInterviews = await _context.Interviews.IgnoreQueryFilters().AsNoTracking()
                .Where(i => i.ApplicationId == applicationId && !i.Events.Any())
                .Select(i => new { Round = i.Stage.Name, i.ScheduledAt, i.CreatedBy, i.CreatedOn }).ToListAsync(ct);

            events.AddRange(oldInterviews.Select(i => new TrackEventDto { Kind = TrackKinds.Interview, Title = $"{i.Round} scheduled", Details = $"For {i.ScheduledAt:dd MMM yyyy, HH:mm}", ByName = Name(i.CreatedBy), At = Local(i.CreatedOn) }));

            if (app.KekaPushedOn is DateTime keka)
                events.Add(new TrackEventDto { Kind = TrackKinds.Keka, Title = "Entered in KEKA", ByName = Name(app.KekaPushedBy), At = Local(keka) });

            return events.OrderByDescending(e => e.At).ToList();
        }

        public async Task DeleteCandidateAsync(int applicationId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();

            var application = await VisibleForList(me)
                .AsTracking()
                .FirstOrDefaultAsync(a => a.ApplicationId == applicationId, ct)
                ?? throw new DataNotFoundException("The candidate was not found.");

            if (application.IsDeleted)
                throw new DataNotFoundException("This candidate has already been deleted.");

            var now = DateTime.UtcNow;

            application.IsDeleted = true;
            application.DeletedAt = now;
            application.DeletedBy = me.UserId;
            application.ModifiedBy = me.UserId;
            application.ModifiedOn = now;

            _context.AuditLogs.Add(new AuditLog
            {
                EntityName = AuditActions.EntityCandidate,
                EntityId = application.CandidateId,
                Action = AuditActions.Update,
                Summary = $"Candidate application {applicationId} was deleted.",
                ChangedBy = me.UserId
            });

            await _context.SaveChangesAsync(ct);

            _log.LogInformation("Candidate application {ApplicationId} deleted by user {UserId}", applicationId, me.UserId);
        }

        private static string? Matched(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;

            try
            {
                var skills = System.Text.Json.JsonSerializer.Deserialize<List<string>>(json) ?? [];
                return skills.Count == 0 ? null : "Matched: " + string.Join(", ", skills);
            }
            catch (System.Text.Json.JsonException)
            {
                return null;
            }
        }

        private static DateTime Local(DateTime utc) => AppClock.FromUtc(utc);

        private IQueryable<CandidateApplication> VisibleForList(UserDetail me) =>
      _context.CandidateApplications.Where(a =>
          a.IsActive &&
          !a.IsDeleted &&
          !a.Requisition.IsDeleted &&
          (me.IsHrManager || a.Requisition.RecruiterUserId == me.UserId));

        private IQueryable<CandidateApplication> Visible(UserDetail me) =>
            VisibleForList(me).Where(a => !a.IsDeleted);

        private IQueryable<CandidateListItemDto> Project(IQueryable<CandidateApplication> query) =>
            query.AsNoTracking().Select(a => new CandidateListItemDto
            {
                ApplicationId = a.ApplicationId,
                CandidateId = a.CandidateId,
                FullName = a.Candidate.FullName,
                Mobile = a.Candidate.Mobile,
                Email = a.Candidate.Email,
                ExperienceYrs = a.Candidate.ExperienceYrs,
                CurrentCompany = a.Candidate.CurrentCompany,
                Location = a.Candidate.Location,
                CtcLpa = a.Candidate.CtcLpa,
                ExpectedCtcLpa = a.Candidate.ExpectedCtcLpa,
                NoticePeriod = a.Candidate.NoticePeriod,
                RelevantExperienceYrs = a.Candidate.RelevantExperienceYrs,
                PrimarySkills = a.Candidate.PrimarySkills,
                SecondarySkills = a.Candidate.SecondarySkills,
                PreferredLocation = a.Candidate.PreferredLocation,
                AlternateMobile = a.Candidate.AlternateMobile,
                YearOfPassing = a.Candidate.YearOfPassing,
                SourceName = a.Candidate.Source.Name,
                RequisitionId = a.RequisitionId,
                ReqCode = a.Requisition.ReqCode,
                Title = a.Requisition.Title,
                RecruiterUserId = a.Requisition.RecruiterUserId,
                RecruiterName = a.Requisition.Recruiter.FullName,
                CallStatus = a.CallStatus.Name,
                ScreeningStatus = a.ScreeningStatus.Name,
                StageId = a.StageId,
                StageName = a.PipelineStage != null ? a.PipelineStage.Name : null,
                AtsScore = _context.AtsScoreRequests
                    .Where(r => r.ApplicationId == a.ApplicationId && r.Score != null)
                    .OrderByDescending(r => r.RequestId)
                    .Select(r => r.Score)
                    .FirstOrDefault(),
                CallbackAt = a.CallbackAt,
                KekaPushedOn = a.KekaPushedOn,
                CreatedOn = a.CreatedOn,
                IsDeleted = a.IsDeleted
            });
    }
}
