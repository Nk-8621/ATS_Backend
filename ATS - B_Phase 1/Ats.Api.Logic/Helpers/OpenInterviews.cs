using Ats.Api.Logic.Common.Constants;
using Ats.Api.Repository;
using Ats.Api.Repository.Models;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Logic.Helpers
{
    /// <summary>
    /// Cancels a candidate's interviews that are still open (Scheduled, or Held with no scorecards yet), so the panel is not
    /// left with an interview for a candidate who no longer needs it. Agreed 23 Dec: rejecting a candidate cancels them.
    /// The caller saves the changes, so they go in the same transaction as the stage change.
    /// </summary>
    public static class OpenInterviews
    {
        public static async Task<int> CancelAsync(IApplicationDbContext context, IReadOnlyCollection<int> applicationIds, string reason, int userId, CancellationToken ct)
        {
            if (applicationIds.Count == 0) return 0;
            var open = await context.Interviews
                .AsTracking()
                .Include(i => i.Scorecards)
                .Where(i => applicationIds.Contains(i.ApplicationId)
                         && (i.Status == InterviewStatuses.Scheduled || i.Status == InterviewStatuses.Held))
                .ToListAsync(ct);
            return Cancel(context, open, reason, userId);
        }

        /// <summary>Cancels the given interviews that are still open (Scheduled, or Held with no scorecards); Scorecards must be loaded.</summary>
        public static int Cancel(IApplicationDbContext context, IEnumerable<Interview> interviews, string reason, int userId)
        {
            var now = DateTime.UtcNow;
            var cancelled = 0;
            foreach (var interview in interviews.Where(i => (i.Status == InterviewStatuses.Scheduled || i.Status == InterviewStatuses.Held) && i.Scorecards.Count == 0))
            {
                interview.Status = InterviewStatuses.Cancelled;
                interview.CancelReason = reason;
                interview.CancelledOn = now;
                interview.CancelledBy = userId;
                interview.ModifiedBy = userId;
                interview.ModifiedOn = now;
                context.InterviewEvents.Add(new InterviewEvent
                {
                    InterviewId = interview.InterviewId,
                    EventType = InterviewEventTypes.Cancelled,
                    Details = $"Cancelled · {reason}",
                    CreatedBy = userId
                });
                cancelled++;
            }
            return cancelled;
        }
    }
}
