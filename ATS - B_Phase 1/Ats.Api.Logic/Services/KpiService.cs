using System.Globalization;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.CustomExceptions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Helpers;
using Ats.Api.Logic.Requests;
using Ats.Api.Repository;
using Ats.Api.Repository.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ats.Api.Logic.Services
{
    /// <summary>
    /// Recruiter KPIs: a standing monthly target per KPI (set by the HR Manager) against the month's actuals.
    /// KPIs as in the approved prototype and the KpiTargets table: calls made, connect rate (%), shortlisted,
    /// interviews scheduled, selected, joined. Recruiters see only their own row.
    /// </summary>
    public sealed class KpiService : IKpiService
    {
        private readonly IApplicationDbContext _context;
        private readonly ILogger<KpiService> _log;

        public KpiService(IApplicationDbContext context, ILogger<KpiService> log)
        {
            _context = context;
            _log = log;
        }

        public async Task<List<RecruiterKpiDto>> GetKpisAsync(string? month, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            DateOnly first;
            if (string.IsNullOrWhiteSpace(month)) first = new DateOnly(AppClock.Today.Year, AppClock.Today.Month, 1);
            else if (!DateOnly.TryParseExact(month.Trim() + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out first))
            {
                var errors = new ValidationErrors();
                errors.Add("month", "Use the format yyyy-MM.");
                errors.ThrowIfAny();
            }
            var start = first.ToDateTime(TimeOnly.MinValue);
            var end = first.AddMonths(1).ToDateTime(TimeOnly.MinValue);

            var recruiters = await _context.Users
                .Where(u => u.IsActive && u.Role.RoleCode == RoleCodes.Recruiter && (me.IsHrManager || u.UserId == me.UserId))
                .OrderBy(u => u.FullName).Select(u => new { u.UserId, u.FullName }).ToListAsync(ct);
            var ids = recruiters.Select(r => r.UserId).ToList();

            var targets = await _context.KpiTargets.Where(t => ids.Contains(t.RecruiterUserId)).ToListAsync(ct);
            // ActionDate is the India date of each call / screening / stage change.
            var history = await _context.StatusHistories
                .Where(h => h.ActionDate >= start && h.ActionDate < end && ids.Contains(h.CandidateApplication.Requisition.RecruiterUserId))
                .Select(h => new { h.CandidateApplication.Requisition.RecruiterUserId, h.ApplicationId, h.FieldName, h.NewValue })
                .ToListAsync(ct);
            // Interviews scheduled in the month (by the day they were scheduled), cancelled ones included.
            var startUtc = start.AddMinutes(-330);
            var endUtc = end.AddMinutes(-330);
            var scheduled = await _context.InterviewEvents
                .Where(e => e.EventType == InterviewEventTypes.Scheduled && e.CreatedOn >= startUtc && e.CreatedOn < endUtc
                         && ids.Contains(e.Interview.Application.Requisition.RecruiterUserId))
                .GroupBy(e => e.Interview.Application.Requisition.RecruiterUserId).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);

            return recruiters.Select(r =>
            {
                var mine = history.Where(h => h.RecruiterUserId == r.UserId).ToList();
                var calls = mine.Where(h => h.FieldName == HistoryFields.Call && h.NewValue != "Not called").ToList();
                int Reached(string field, string value) => mine.Where(h => h.FieldName == field && h.NewValue == value).Select(h => h.ApplicationId).Distinct().Count();
                decimal Actual(string code) => code switch
                {
                    KpiCodes.Calls => calls.Count,
                    KpiCodes.ConnectRate => calls.Count == 0 ? 0 : Math.Round(100m * calls.Count(h => h.NewValue is "Connected" or "Interested") / calls.Count, 0),
                    KpiCodes.Shortlisted => Reached(HistoryFields.Screening, "Shortlisted"),
                    KpiCodes.Scheduled => scheduled.FirstOrDefault(s => s.Key == r.UserId)?.N ?? 0,
                    KpiCodes.Selected => Reached(HistoryFields.Stage, "Selected"),
                    KpiCodes.Onboarded => Reached(HistoryFields.Stage, "Joined"),
                    _ => 0
                };
                return new RecruiterKpiDto
                {
                    RecruiterUserId = r.UserId,
                    RecruiterName = r.FullName,
                    Kpis = KpiCodes.All.Select(k => new KpiValueDto
                    {
                        KpiCode = k.Code,
                        Name = k.Name,
                        Target = targets.FirstOrDefault(t => t.RecruiterUserId == r.UserId && t.KpiCode == k.Code)?.TargetValue,
                        Actual = Actual(k.Code)
                    }).ToList()
                };
            }).ToList();
        }

        public async Task<List<RecruiterKpiDto>> SaveTargetsAsync(SaveKpiTargetsRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            if (!me.IsHrManager) throw new ForbiddenException("Only the HR Manager can set KPI targets.");

            var errors = new ValidationErrors();
            var items = request?.Targets ?? [];
            if (items.Count == 0) errors.Add("targets", "Enter at least one target.");
            var recruiterIds = await _context.Users.Where(u => u.IsActive && u.Role.RoleCode == RoleCodes.Recruiter).Select(u => u.UserId).ToListAsync(ct);
            foreach (var (t, i) in items.Select((t, i) => (t, i)))
            {
                if (t.RecruiterUserId is null || !recruiterIds.Contains(t.RecruiterUserId.Value)) errors.Add($"targets[{i}].recruiterUserId", "Choose an active recruiter.");
                if (t.KpiCode is null || !KpiCodes.All.Any(k => k.Code == t.KpiCode)) errors.Add($"targets[{i}].kpiCode", "Choose a KPI.");
                if (t.TargetValue is not null && (t.TargetValue < 0 || t.TargetValue > (t.KpiCode == KpiCodes.ConnectRate ? 100 : KpiCodes.MaxTarget))) errors.Add($"targets[{i}].targetValue", t.KpiCode == KpiCodes.ConnectRate ? "Connect rate must be 0 to 100 (%)." : $"Target must be 0 to {KpiCodes.MaxTarget}.");
            }
            errors.ThrowIfAny();

            var existing = await _context.KpiTargets.AsTracking().ToListAsync(ct);
            foreach (var t in items)
            {
                var row = existing.FirstOrDefault(e => e.RecruiterUserId == t.RecruiterUserId && e.KpiCode == t.KpiCode);
                if (t.TargetValue is null)
                {
                    if (row is not null) _context.KpiTargets.Remove(row); // blank = no target
                    continue;
                }
                if (row is null)
                {
                    row = new KpiTarget { RecruiterUserId = t.RecruiterUserId!.Value, KpiCode = t.KpiCode! };
                    _context.KpiTargets.Add(row);
                    existing.Add(row);
                }
                row.TargetValue = Math.Round(t.TargetValue.Value, 2);
                row.ModifiedBy = me.UserId;
                row.ModifiedOn = DateTime.UtcNow;
            }
            await _context.SaveChangesAsync(ct);
            _log.LogInformation("KPI targets saved by user {UserId} ({Count} rows)", me.UserId, items.Count);
            return await GetKpisAsync(null, ct);
        }
    }
}
