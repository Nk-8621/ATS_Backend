using Ats.Api.Repository.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Ats.Api.Repository
{
    public interface IApplicationDbContext
    {
        DbSet<TEntity> Set<TEntity>() where TEntity : class;
        int SaveChanges();
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

        /// <summary>Used to run several SaveChanges calls in one transaction.</summary>
        DatabaseFacade Database { get; }

        DbSet<Role> Roles { get; set; }
        DbSet<User> Users { get; set; }
        DbSet<Requisition> Requisitions { get; set; }
        DbSet<AuditLog> AuditLogs { get; set; }
        DbSet<JobDescription> JobDescriptions { get; set; }
        DbSet<Document> Documents { get; set; }
        DbSet<CandidateSource> CandidateSources { get; set; }
        DbSet<Candidate> Candidates { get; set; }
        DbSet<CandidateApplication> CandidateApplications { get; set; }
        DbSet<PipelineStage> PipelineStages { get; set; }
        DbSet<Interview> Interviews { get; set; }
        DbSet<StatusHistory> StatusHistories { get; set; }
        DbSet<CallStatuses> CallStatuses { get; set; }
        DbSet<ScreeningStatus> ScreeningStatuses { get; set; }
        DbSet<ApplicationRemark> ApplicationRemarks { get; set; }
        DbSet<AtsScoreRequest> AtsScoreRequests { get; set; }
        DbSet<Interviewer> Interviewers { get; set; }
        DbSet<InterviewPanelMember> InterviewPanelMembers { get; set; }
        DbSet<InterviewScorecard> InterviewScorecards { get; set; }
        DbSet<ScorecardRating> ScorecardRatings { get; set; }
        DbSet<InterviewEvent> InterviewEvents { get; set; }
        DbSet<EvaluationCriterion> EvaluationCriteria { get; set; }
        DbSet<KpiTarget> KpiTargets { get; set; }
    }
}
