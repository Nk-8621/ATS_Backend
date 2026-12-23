using Ats.Api.Repository.Models;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Repository
{
    /// <summary>
    /// EF Core context for the ATS database. The tables are created by the scripts in the Database folder
    /// (no EF migrations), so the model here must match those scripts.
    /// </summary>
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options), IApplicationDbContext
    {
        public DbSet<Role> Roles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Requisition> Requisitions { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<JobDescription> JobDescriptions { get; set; }
        public DbSet<Document> Documents { get; set; }
        public DbSet<CandidateSource> CandidateSources { get; set; }
        public DbSet<Candidate> Candidates { get; set; }
        public DbSet<CandidateApplication> CandidateApplications { get; set; }
        public DbSet<PipelineStage> PipelineStages { get; set; }
        public DbSet<Interview> Interviews { get; set; }
        public DbSet<StatusHistory> StatusHistories { get; set; }

        public DbSet<CallStatuses> CallStatuses { get; set; }
        public DbSet<ScreeningStatus> ScreeningStatuses { get; set; }
        public DbSet<ApplicationRemark> ApplicationRemarks { get; set; }
        public DbSet<AtsScoreRequest> AtsScoreRequests { get; set; }
        public DbSet<Interviewer> Interviewers { get; set; }
        public DbSet<InterviewPanelMember> InterviewPanelMembers { get; set; }
        public DbSet<InterviewScorecard> InterviewScorecards { get; set; }
        public DbSet<ScorecardRating> ScorecardRatings { get; set; }
        public DbSet<InterviewEvent> InterviewEvents { get; set; }
        public DbSet<EvaluationCriterion> EvaluationCriteria { get; set; }
        public DbSet<KpiTarget> KpiTargets { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("dbo");

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(e => e.Username).IsUnique();
                entity.Property(e => e.CreatedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
            });

            modelBuilder.Entity<Requisition>(entity =>
            {
                entity.HasIndex(e => e.ReqCode).IsUnique();
                // Filled by the database default from dbo.RequisitionCodeSeq; EF reads it back after insert.
                entity.Property(e => e.ReqCode)
                    .HasDefaultValueSql("('REQ-' + CAST(NEXT VALUE FOR dbo.RequisitionCodeSeq AS VARCHAR(10)))");
                entity.Property(e => e.CreatedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
                entity.HasOne(e => e.Recruiter)
                    .WithMany()
                    .HasForeignKey(e => e.RecruiterUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<JobDescription>(entity =>
            {
                entity.HasIndex(e => e.RequisitionId).IsUnique();
                entity.Property(e => e.CreatedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
                entity.HasOne(e => e.Requisition)
                    .WithOne(r => r.JobDescription)
                    .HasForeignKey<JobDescription>(e => e.RequisitionId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.JdDocument)
                    .WithMany()
                    .HasForeignKey(e => e.JdDocumentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Document>(entity =>
            {
                entity.HasIndex(e => e.StoredFileName).IsUnique();
                entity.Property(e => e.UploadedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
            });

            modelBuilder.Entity<Candidate>(entity =>
            {
                entity.HasIndex(e => e.Mobile).IsUnique();
                entity.HasIndex(e => e.Email).IsUnique();
                entity.Property(e => e.Mobile).IsFixedLength();
                entity.Property(e => e.CreatedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
                entity.HasOne(e => e.Source).WithMany().HasForeignKey(e => e.SourceId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<CandidateApplication>(entity =>
            {
                entity.HasIndex(e => new { e.CandidateId, e.RequisitionId }).IsUnique();
                entity.Property(e => e.CreatedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
                entity.HasOne(e => e.Candidate).WithMany().HasForeignKey(e => e.CandidateId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Requisition).WithMany().HasForeignKey(e => e.RequisitionId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.PipelineStage).WithMany(s => s.CandidateApplications).HasForeignKey(e => e.StageId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.CallStatus).WithMany(s => s.CandidateApplications).HasForeignKey(e => e.CallStatusId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.ScreeningStatus).WithMany(s => s.CandidateApplications).HasForeignKey(e => e.ScreeningStatusId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Interview>(entity =>
            {
                // One ACTIVE interview per round (UX_Interviews_ActiveRound); cancelled / no-show rows are history.
                entity.HasIndex(e => new { e.ApplicationId, e.StageId }, "UX_Interviews_ActiveRound").IsUnique().HasFilter("[Status] IN ('Scheduled', 'Held', 'Completed')");
                entity.Property(e => e.CreatedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
                entity.Property(e => e.ContactPhone).IsFixedLength();
                // Every existing screen (pipeline, profiles, status tracker) sees only the active round.
                // The Interviews module reads cancelled / no-show rows with IgnoreQueryFilters().
                entity.HasQueryFilter(e => e.Status == "Scheduled" || e.Status == "Held" || e.Status == "Completed");
                entity.HasOne(e => e.Application).WithMany(a => a.Interviews).HasForeignKey(e => e.ApplicationId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Stage).WithMany().HasForeignKey(e => e.StageId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<StatusHistory>(entity =>
            {
                entity.Property(e => e.ChangedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
                entity.HasOne(e => e.CandidateApplication).WithMany().HasForeignKey(e => e.ApplicationId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.ChangedByUser).WithMany().HasForeignKey(e => e.ChangedBy).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.Property(e => e.ChangedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
            });
            modelBuilder.Entity<ApplicationRemark>(entity =>
            {
                entity.HasOne(e => e.CandidateApplication)
                .WithMany()
                .HasForeignKey(e => e.ApplicationId)
                .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.CreatedByUser)
                .WithMany()
                .HasForeignKey(e => e.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<AtsScoreRequest>(entity =>
            {
                entity.Property(e => e.Status).HasDefaultValue("Pending");
                entity.Property(e => e.RequestedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
                entity.HasIndex(e => e.ApplicationId, "UX_AtsScore_OneOpenPerApplication").IsUnique().HasFilter("[Status] IN ('Pending', 'Processing')");
                entity.HasOne(e => e.Application).WithMany().HasForeignKey(e => e.ApplicationId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.ResumeDocument).WithMany().HasForeignKey(e => e.ResumeDocumentId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Interviewer>(entity =>
            {
                entity.Property(e => e.CreatedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
            });

            modelBuilder.Entity<InterviewPanelMember>(entity =>
            {
                entity.HasKey(e => new { e.InterviewId, e.InterviewerId });
                entity.HasOne(e => e.Interview).WithMany(i => i.PanelMembers).HasForeignKey(e => e.InterviewId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Interviewer).WithMany().HasForeignKey(e => e.InterviewerId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<InterviewScorecard>(entity =>
            {
                entity.HasIndex(e => new { e.InterviewId, e.InterviewerId }).IsUnique();
                entity.Property(e => e.RecordedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
                entity.HasOne(e => e.Interview).WithMany(i => i.Scorecards).HasForeignKey(e => e.InterviewId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Interviewer).WithMany().HasForeignKey(e => e.InterviewerId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<ScorecardRating>(entity =>
            {
                entity.HasKey(e => new { e.ScorecardId, e.Criterion });
                entity.HasOne(e => e.Scorecard).WithMany(s => s.Ratings).HasForeignKey(e => e.ScorecardId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<InterviewEvent>(entity =>
            {
                entity.Property(e => e.CreatedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
                entity.HasOne(e => e.Interview).WithMany(i => i.Events).HasForeignKey(e => e.InterviewId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.CreatedByUser).WithMany().HasForeignKey(e => e.CreatedBy).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<KpiTarget>(entity =>
            {
                entity.HasIndex(e => new { e.RecruiterUserId, e.KpiCode }).IsUnique();
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}
