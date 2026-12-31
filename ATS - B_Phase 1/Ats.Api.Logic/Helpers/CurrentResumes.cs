using Ats.Api.Logic.Common.Constants;
using Ats.Api.Repository;
using Ats.Api.Repository.Models;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Logic.Helpers
{
    /// <summary>
    /// One resume per requisition (30 Dec, script 23): a resume uploaded on a requisition belongs to that application
    /// (Documents.ApplicationId). An application's current resume is its own latest one; when it has none yet, the
    /// candidate's older resume from before this change (ApplicationId NULL) is used. PAN copies stay per candidate.
    /// </summary>
    public static class CurrentResumes
    {
        /// <summary>Current resume per ApplicationId (applications without any resume are left out).</summary>
        public static async Task<Dictionary<int, Document>> ForApplicationsAsync(
            IApplicationDbContext context, IReadOnlyCollection<(int ApplicationId, int CandidateId)> applications, CancellationToken ct)
        {
            if (applications.Count == 0) return [];
            var candidateIds = applications.Select(a => a.CandidateId).Distinct().ToList();
            var resumes = await context.Documents.AsNoTracking()
                .Where(d => d.OwnerType == DocumentOwnerTypes.Candidate && d.DocType == DocumentTypes.Resume
                         && !d.IsDeleted && candidateIds.Contains(d.OwnerId))
                .ToListAsync(ct);

            var result = new Dictionary<int, Document>();
            foreach (var (applicationId, candidateId) in applications.Distinct())
            {
                var mine = resumes.Where(d => d.OwnerId == candidateId).ToList();
                var current = mine.Where(d => d.ApplicationId == applicationId).MaxBy(d => d.DocumentId)
                           ?? mine.Where(d => d.ApplicationId == null).MaxBy(d => d.DocumentId);
                if (current != null) result[applicationId] = current;
            }
            return result;
        }

        public static async Task<Document?> ForApplicationAsync(IApplicationDbContext context, int applicationId, int candidateId, CancellationToken ct) =>
            (await ForApplicationsAsync(context, [(applicationId, candidateId)], ct)).GetValueOrDefault(applicationId);
    }
}
