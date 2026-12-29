using System.Text.Json;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.CustomExceptions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Helpers;
using Ats.Api.Logic.Options;
using Ats.Api.Logic.Requests;
using Ats.Api.Repository;
using Ats.Api.Repository.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ats.Api.Logic.Services
{
    /// <summary>
    /// ATS scores (resume against the requisition's JD), worked out by the Data Science scoring app.
    /// Rules:
    /// - A resume is sent for scoring only when a recruiter / HR Manager clicks Generate (never on save or upload).
    /// - At most one open (Pending/Processing) request per candidate on a requisition; a second click is skipped.
    /// - The candidate needs a resume and the requisition needs a JD.
    /// - The scoring app picks Pending rows (marked Processing so no one else gets them) and answers by RequestId.
    ///   A row picked but not answered within AtsScoring:StuckAfterMinutes is offered again.
    /// - A score is "outdated" when a newer resume is uploaded or the JD is changed after it was requested.
    /// - With DsScoring:Enabled, Generate sends the candidates straight to the DS app (one batch per requisition) and marks
    ///   them Processing; the DS app answers each one on the same result / failed endpoints. Pick-up is then not used.
    ///   If the DS app cannot be reached the candidates are marked Failed at once, so HR can click Retry.
    /// </summary>
    public sealed class AtsScoreService : IAtsScoreService
    {
        private static readonly char[] SkillSeparators = [',', ';', '\n', '\r', '|', '•'];
        private static readonly string[] OpenStatuses = [AtsScoreStatuses.Pending, AtsScoreStatuses.Processing];

        private readonly IApplicationDbContext _context;
        private readonly IFileStorageService _fileStorage;
        private readonly AtsScoringOptions _options;
        private readonly DsScoringOptions _dsOptions;
        private readonly IDsScoringClient _ds;
        private readonly ILogger<AtsScoreService> _log;

        public AtsScoreService(
            IApplicationDbContext context,
            IFileStorageService fileStorage,
            IOptions<AtsScoringOptions> options,
            IOptions<DsScoringOptions> dsOptions,
            IDsScoringClient ds,
            ILogger<AtsScoreService> log)
        {
            _context = context;
            _fileStorage = fileStorage;
            _options = options.Value;
            _dsOptions = dsOptions.Value;
            _ds = ds;
            _log = log;
        }

        // ------------------------------------------------------------------ recruiter / HR Manager

        public async Task<GenerateAtsScoresResponse> GenerateAsync(GenerateAtsScoresRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var ids = request?.ApplicationIds?.Where(id => id > 0).Distinct().ToList() ?? [];
            if (ids.Count == 0)
            {
                throw new ValidationFailedException(
                    new Dictionary<string, string[]> { ["applicationIds"] = ["Choose at least one candidate."] },
                    "Choose at least one candidate.");
            }
            if (ids.Count > AtsScoreLimits.MaxGenerate)
            {
                throw new ValidationFailedException(
                    new Dictionary<string, string[]> { ["applicationIds"] = [$"Choose up to {AtsScoreLimits.MaxGenerate} candidates at a time."] },
                    $"Choose up to {AtsScoreLimits.MaxGenerate} candidates at a time.");
            }

            var visibleRequisitions = _context.Requisitions.VisibleTo(me).Select(r => r.RequisitionId);
            var applications = await _context.CandidateApplications
                .Include(a => a.Candidate)
                .Where(a => ids.Contains(a.ApplicationId) && a.IsActive && visibleRequisitions.Contains(a.RequisitionId))
                .ToListAsync(ct);
            if (applications.Count != ids.Count)
            {
                throw new DataNotFoundException("One or more candidates were not found.");
            }

            var resumes = await CurrentResumesAsync(applications.Select(a => a.CandidateId).Distinct().ToList(), ct);
            var jdUpdated = await JdUpdatedOnAsync(applications.Select(a => a.RequisitionId).Distinct().ToList(), ct);
            if (_dsOptions.Enabled) await FailUnansweredAsync(ids, ct);
            var open = await _context.AtsScoreRequests
                .Where(r => ids.Contains(r.ApplicationId) && OpenStatuses.Contains(r.Status))
                .Select(r => r.ApplicationId)
                .ToListAsync(ct);

            var response = new GenerateAtsScoresResponse();
            var queued = new List<AtsScoreRequest>();
            foreach (var a in applications.OrderBy(a => a.Candidate.FullName))
            {
                string? reason =
                    open.Contains(a.ApplicationId) ? "A score is already being generated." :
                    !resumes.ContainsKey(a.CandidateId) ? "Upload a resume first." :
                    !jdUpdated.ContainsKey(a.RequisitionId) ? "Add a JD to the requisition first." :
                    null;
                if (reason != null)
                {
                    response.Skipped.Add(new AtsScoreSkippedDto { ApplicationId = a.ApplicationId, CandidateName = a.Candidate.FullName, Reason = reason });
                    continue;
                }

                var row = new AtsScoreRequest
                {
                    ApplicationId = a.ApplicationId,
                    ResumeDocumentId = resumes[a.CandidateId],
                    JdUpdatedOn = jdUpdated[a.RequisitionId],
                    Status = AtsScoreStatuses.Pending,
                    RequestedBy = me.UserId
                };
                _context.AtsScoreRequests.Add(row);
                queued.Add(row);
                response.Queued++;
            }

            if (response.Queued > 0)
            {
                try
                {
                    await _context.SaveChangesAsync(ct); // one SaveChanges = one transaction
                }
                catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("UX_AtsScore_OneOpenPerApplication", StringComparison.OrdinalIgnoreCase) == true)
                {
                    // Someone else clicked Generate for the same candidate at the same moment.
                    throw new ValidationFailedException(new Dictionary<string, string[]>(),
                        "A score is already being generated for one of these candidates. Refresh and try again.");
                }
            }

            _log.LogInformation("ATS score requested for {Queued} candidate(s), {Skipped} skipped, by user {UserId}",
                response.Queued, response.Skipped.Count, me.UserId);

            if (_dsOptions.Enabled && queued.Count > 0) await SendToDsAsync(queued.Select(r => r.RequestId).ToList(), ct);

            var latest = await GetLatestAsync(ids, ct);
            response.Scores = latest.Values.ToList();
            return response;
        }

        public async Task<Dictionary<int, AtsScoreDto>> GetLatestAsync(IReadOnlyCollection<int> applicationIds, CancellationToken ct)
        {
            var ids = applicationIds.Distinct().ToList();
            if (ids.Count == 0) return [];

            var latestIds = await _context.AtsScoreRequests
                .Where(r => ids.Contains(r.ApplicationId))
                .GroupBy(r => r.ApplicationId)
                .Select(g => g.Max(r => r.RequestId))
                .ToListAsync(ct);
            if (latestIds.Count == 0) return [];

            var lastDoneIds = await _context.AtsScoreRequests
                .Where(r => ids.Contains(r.ApplicationId) && r.Status == AtsScoreStatuses.Done)
                .GroupBy(r => r.ApplicationId)
                .Select(g => g.Max(r => r.RequestId))
                .ToListAsync(ct);

            var wanted = latestIds.Concat(lastDoneIds).Distinct().ToList();
            var rows = await _context.AtsScoreRequests.Where(r => wanted.Contains(r.RequestId)).ToListAsync(ct);

            var apps = await _context.CandidateApplications
                .Where(a => ids.Contains(a.ApplicationId))
                .Select(a => new { a.ApplicationId, a.CandidateId, a.RequisitionId })
                .ToListAsync(ct);
            var resumes = await CurrentResumesAsync(apps.Select(a => a.CandidateId).Distinct().ToList(), ct);
            var jdUpdated = await JdUpdatedOnAsync(apps.Select(a => a.RequisitionId).Distinct().ToList(), ct);

            var result = new Dictionary<int, AtsScoreDto>();
            foreach (var latest in rows.Where(r => latestIds.Contains(r.RequestId)))
            {
                var done = rows.Where(r => r.ApplicationId == latest.ApplicationId && lastDoneIds.Contains(r.RequestId)).MaxBy(r => r.RequestId);
                var app = apps.First(a => a.ApplicationId == latest.ApplicationId);
                var outdated = done != null && (
                    !resumes.TryGetValue(app.CandidateId, out var resumeId) || resumeId != done.ResumeDocumentId ||
                    !jdUpdated.TryGetValue(app.RequisitionId, out var jdOn) || jdOn > done.JdUpdatedOn);

                result[latest.ApplicationId] = new AtsScoreDto
                {
                    ApplicationId = latest.ApplicationId,
                    Status = latest.Status,
                    RequestedOn = Utc(latest.RequestedOn),
                    FailReason = latest.Status == AtsScoreStatuses.Failed ? latest.FailReason : null,
                    Score = done?.Score,
                    MatchedSkills = ReadSkills(done?.MatchedSkills),
                    ScoredOn = done?.CompletedOn is { } c ? Utc(c) : null,
                    IsOutdated = outdated
                };
            }
            return result;
        }

        // ------------------------------------------------------------------ Data Science scoring app

        public async Task<List<AtsScoringWorkItemDto>> ClaimPendingAsync(int? take, CancellationToken ct)
        {
            // With one-click DS scoring the ATS sends the work itself; nothing is handed out for pick-up.
            if (_dsOptions.Enabled)
            {
                _log.LogInformation("Pick-up of ATS score requests skipped: DsScoring is enabled (Generate sends them to the DS app)");
                return [];
            }

            var count = Math.Clamp(take ?? AtsScoreLimits.DefaultTake, 1, AtsScoreLimits.MaxTake);
            var now = DateTime.UtcNow;
            var stuckBefore = now.AddMinutes(-Math.Max(1, _options.StuckAfterMinutes));

            var candidates = await _context.AtsScoreRequests
                .Where(r => r.Status == AtsScoreStatuses.Pending || (r.Status == AtsScoreStatuses.Processing && r.PickedOn < stuckBefore))
                .OrderBy(r => r.RequestId)
                .Select(r => r.RequestId)
                .Take(count)
                .ToListAsync(ct);
            if (candidates.Count == 0) return [];

            // Claim in one UPDATE that re-checks the status: if two pick-ups run at once, each row goes to only one of them.
            var token = Guid.NewGuid();
            await _context.AtsScoreRequests
                .Where(r => candidates.Contains(r.RequestId)
                         && (r.Status == AtsScoreStatuses.Pending || (r.Status == AtsScoreStatuses.Processing && r.PickedOn < stuckBefore)))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.Status, AtsScoreStatuses.Processing)
                    .SetProperty(r => r.PickedOn, now)
                    .SetProperty(r => r.ClaimToken, token), ct);

            var claimed = await _context.AtsScoreRequests
                .Include(r => r.ResumeDocument)
                .Include(r => r.Application).ThenInclude(a => a.Candidate)
                .Include(r => r.Application).ThenInclude(a => a.Requisition)
                .Where(r => r.ClaimToken == token)
                .OrderBy(r => r.RequestId)
                .ToListAsync(ct);

            var requisitionIds = claimed.Select(r => r.Application.RequisitionId).Distinct().ToList();
            var jds = await _context.JobDescriptions.Where(j => requisitionIds.Contains(j.RequisitionId)).ToListAsync(ct);

            _log.LogInformation("Scoring app picked {Count} ATS score request(s)", claimed.Count);
            return claimed.Select(r =>
            {
                var jd = jds.FirstOrDefault(j => j.RequisitionId == r.Application.RequisitionId);
                var requisition = r.Application.Requisition;
                return new AtsScoringWorkItemDto
                {
                    RequestId = r.RequestId,
                    ApplicationId = r.ApplicationId,
                    CandidateId = r.Application.CandidateId,
                    CandidateName = r.Application.Candidate.FullName,
                    RequisitionId = requisition.RequisitionId,
                    ReqCode = requisition.ReqCode,
                    RoleName = requisition.Title,
                    ResumeFilePath = _fileStorage.GetFullPath(DocumentTypes.Resume, r.ResumeDocument.StoredFileName),
                    ResumeFileName = r.ResumeDocument.OriginalFileName,
                    JdKeySkills = SplitSkills(jd?.KeySkills),
                    JdText = JdText(requisition.Title, jd)
                };
            }).ToList();
        }

        public async Task SaveResultAsync(int requestId, AtsScoreResultRequest? request, CancellationToken ct)
        {
            var errors = new ValidationErrors();
            var score = request?.Score is { } s ? Math.Round(s, 2, MidpointRounding.AwayFromZero) : (decimal?)null;
            if (score is null) errors.Add("score", "Send the score.");
            else if (score < 0 || score > 100) errors.Add("score", "The score must be between 0 and 100.");

            var skills = (request?.MatchedSkills ?? [])
                .Select(x => x?.Trim())
                .Where(x => !string.IsNullOrEmpty(x))
                .Select(x => x!.Length > AtsScoreLimits.SkillLength ? x[..AtsScoreLimits.SkillLength] : x)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var skillsJson = JsonSerializer.Serialize(skills);
            if (skillsJson.Length > AtsScoreLimits.MatchedSkillsJson) errors.Add("matchedSkills", "Too many matched skills; send at most about 2000 characters.");
            errors.ThrowIfAny();

            var row = await GetOpenForAnswerAsync(requestId, ct);
            row.Status = AtsScoreStatuses.Done;
            row.Score = score;
            row.MatchedSkills = skillsJson;
            row.FailReason = null;
            row.CompletedOn = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);

            _log.LogInformation("ATS score {Score} saved for request {RequestId} (application {ApplicationId})", score, requestId, row.ApplicationId);
        }

        public async Task SaveFailureAsync(int requestId, AtsScoreFailedRequest? request, CancellationToken ct)
        {
            var reason = request?.Reason?.Trim();
            if (string.IsNullOrEmpty(reason))
            {
                throw new ValidationFailedException(new Dictionary<string, string[]> { ["reason"] = ["Send the reason."] }, "Send the reason.");
            }
            if (reason.Length > AtsScoreLimits.FailReason) reason = reason[..AtsScoreLimits.FailReason];

            var row = await GetOpenForAnswerAsync(requestId, ct);
            row.Status = AtsScoreStatuses.Failed;
            row.FailReason = reason;
            row.CompletedOn = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);

            _log.LogWarning("ATS score request {RequestId} failed: {Reason}", requestId, reason);
        }

        // ------------------------------------------------------------------ one-click DS scoring

        /// <summary>Marks the new requests Processing and sends them to the DS app, one batch per requisition (max 50 each).</summary>
        private async Task SendToDsAsync(List<int> requestIds, CancellationToken ct)
        {
            var rows = await _context.AtsScoreRequests.AsTracking()
                .Include(r => r.ResumeDocument)
                .Include(r => r.Application).ThenInclude(a => a.Candidate)
                .Include(r => r.Application).ThenInclude(a => a.Requisition)
                .Where(r => requestIds.Contains(r.RequestId))
                .OrderBy(r => r.RequestId)
                .ToListAsync(ct);
            var requisitionIds = rows.Select(r => r.Application.RequisitionId).Distinct().ToList();
            var jds = await _context.JobDescriptions
                .Include(j => j.JdDocument)
                .Where(j => requisitionIds.Contains(j.RequisitionId))
                .ToListAsync(ct);

            // Processing before sending: the DS app may answer before this method ends.
            var now = DateTime.UtcNow;
            var token = Guid.NewGuid();
            foreach (var row in rows)
            {
                row.Status = AtsScoreStatuses.Processing;
                row.PickedOn = now;
                row.ClaimToken = token;
            }
            await _context.SaveChangesAsync(ct);

            foreach (var group in rows.GroupBy(r => r.Application.RequisitionId))
            {
                var requisition = group.First().Application.Requisition;
                var jd = jds.FirstOrDefault(j => j.RequisitionId == group.Key);
                foreach (var chunk in group.Chunk(DsScoringLimits.MaxBatch))
                {
                    var batch = new DsScoringBatch
                    {
                        ReqId = requisition.RequisitionId,
                        ReqCode = requisition.ReqCode,
                        RoleName = requisition.Title,
                        JdFileName = jd?.JdDocument?.StoredFileName,
                        JdText = JdText(requisition.Title, jd),
                        JdKeySkills = SplitSkills(jd?.KeySkills),
                        JdUpdatedOn = chunk[0].JdUpdatedOn.ToString("yyyy-MM-ddTHH:mm:ss.fffffff", System.Globalization.CultureInfo.InvariantCulture),
                        Candidates = chunk.Select(r => new DsScoringCandidate
                        {
                            RequestId = r.RequestId,
                            ApplicationId = r.ApplicationId,
                            CandidateId = r.Application.CandidateId,
                            CandidateName = r.Application.Candidate.FullName,
                            ResumeFileName = r.ResumeDocument.StoredFileName,
                            ResumeOriginalName = r.ResumeDocument.OriginalFileName,
                            ResumeDocumentId = r.ResumeDocumentId
                        }).ToList()
                    };

                    var reason = await _ds.SendBatchAsync(batch, CancellationToken.None);
                    if (reason == null)
                    {
                        _log.LogInformation("Sent {Count} candidate(s) of requisition {RequisitionId} to the DS app", chunk.Length, group.Key);
                        continue;
                    }

                    foreach (var row in chunk)
                    {
                        row.Status = AtsScoreStatuses.Failed;
                        row.FailReason = reason.Length > AtsScoreLimits.FailReason ? reason[..AtsScoreLimits.FailReason] : reason;
                        row.CompletedOn = DateTime.UtcNow;
                    }
                    await _context.SaveChangesAsync(CancellationToken.None);
                    _log.LogWarning("{Count} ATS score request(s) failed to reach the DS app: {Reason}", chunk.Length, reason);
                }
            }
        }

        /// <summary>A request sent to the DS app but not answered within AtsScoring:StuckAfterMinutes is closed, so HR can send it again.</summary>
        private async Task FailUnansweredAsync(List<int> applicationIds, CancellationToken ct)
        {
            var minutes = Math.Max(1, _options.StuckAfterMinutes);
            var before = DateTime.UtcNow.AddMinutes(-minutes);
            var reason = $"No answer from the DS app within {minutes} minutes. Click Retry.";
            var closed = await _context.AtsScoreRequests
                .Where(r => applicationIds.Contains(r.ApplicationId) && r.Status == AtsScoreStatuses.Processing && r.PickedOn < before)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.Status, AtsScoreStatuses.Failed)
                    .SetProperty(r => r.FailReason, reason)
                    .SetProperty(r => r.CompletedOn, DateTime.UtcNow), ct);
            if (closed > 0) _log.LogWarning("{Count} unanswered ATS score request(s) closed before a new Generate", closed);
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Only a picked-up (Processing) request can be answered.</summary>
        private async Task<AtsScoreRequest> GetOpenForAnswerAsync(int requestId, CancellationToken ct)
        {
            var row = await _context.AtsScoreRequests.AsTracking().FirstOrDefaultAsync(r => r.RequestId == requestId, ct)
                ?? throw new DataNotFoundException("The score request was not found.");
            if (row.Status == AtsScoreStatuses.Pending)
            {
                throw new ValidationFailedException(new Dictionary<string, string[]>(), "This request has not been picked up yet. Get it from /api/ats-scoring/pending first.");
            }
            if (row.Status != AtsScoreStatuses.Processing)
            {
                throw new ValidationFailedException(new Dictionary<string, string[]>(), $"This request is already {row.Status}.");
            }
            return row;
        }

        /// <summary>Current (not replaced) resume DocumentId per candidate.</summary>
        private async Task<Dictionary<int, int>> CurrentResumesAsync(List<int> candidateIds, CancellationToken ct)
        {
            var docs = await _context.Documents
                .Where(d => d.OwnerType == DocumentOwnerTypes.Candidate && d.DocType == DocumentTypes.Resume
                         && !d.IsDeleted && candidateIds.Contains(d.OwnerId))
                .Select(d => new { d.OwnerId, d.DocumentId })
                .ToListAsync(ct);
            return docs.GroupBy(d => d.OwnerId).ToDictionary(g => g.Key, g => g.Max(d => d.DocumentId));
        }

        /// <summary>When each requisition's JD was last changed (requisitions without a JD are left out).</summary>
        private async Task<Dictionary<int, DateTime>> JdUpdatedOnAsync(List<int> requisitionIds, CancellationToken ct)
        {
            var jds = await _context.JobDescriptions
                .Where(j => requisitionIds.Contains(j.RequisitionId))
                .Select(j => new { j.RequisitionId, Updated = j.ModifiedOn ?? j.CreatedOn })
                .ToListAsync(ct);
            return jds.GroupBy(j => j.RequisitionId).ToDictionary(g => g.Key, g => g.Max(j => j.Updated));
        }

        internal static List<string> SplitSkills(string? keySkills) =>
            (keySkills ?? string.Empty)
                .Split(SkillSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

        private static string JdText(string roleName, JobDescription? jd)
        {
            var lines = new List<string> { $"Role: {roleName}" };
            if (jd != null)
            {
                if (!string.IsNullOrWhiteSpace(jd.ExperienceRequired)) lines.Add($"Experience: {jd.ExperienceRequired}");
                if (!string.IsNullOrWhiteSpace(jd.Qualification)) lines.Add($"Qualification: {jd.Qualification}");
                if (!string.IsNullOrWhiteSpace(jd.KeySkills)) lines.Add($"Key skills: {jd.KeySkills}");
                if (!string.IsNullOrWhiteSpace(jd.Responsibilities)) lines.Add($"Roles and responsibilities:\n{jd.Responsibilities}");
            }
            return string.Join("\n", lines);
        }

        private static List<string> ReadSkills(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return [];
            try
            {
                return JsonSerializer.Deserialize<List<string>>(json) ?? [];
            }
            catch (JsonException)
            {
                return [json];
            }
        }

        private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }
}
