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

        public DbSet<Candidate> Candidates { get; set; }
        public DbSet<CandidateApplication> CandidateApplications { get; set; }

        public DbSet<CandidateSource> CandidateSources { get; set; }


        public DbSet<CallStatuses> CallStatuses { get; set; }
       
        public DbSet<PipelineStage> PipelineStages { get; set; }
        public DbSet<ApplicationRemark> ApplicationRemarks { get; set; }
        public DbSet<ScreeningStatus> ScreeningStatuses { get; set; }
        public DbSet<StatusHistory> StatusHistories { get; set; }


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

            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.Property(e => e.ChangedOn).HasDefaultValueSql("(SYSUTCDATETIME())");
            });
            modelBuilder.Entity<Candidate>(entity =>
            {
                entity.HasOne(e => e.CandidateSource)
                .WithMany(e => e.Candidates)
                .HasForeignKey(e => e.SourceId)
                .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.CreatedByUser)
                .WithMany()
                .HasForeignKey(e => e.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.ModifiedByUser)
                .WithMany()
                .HasForeignKey(e => e.ModifiedBy)
                .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<CandidateApplication>(entity =>
            {
                entity.HasOne(e => e.Candidate)
                .WithMany()
                .HasForeignKey(e => e.CandidateId)
                .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Requisition)
                .WithMany()
                .HasForeignKey(e => e.RequisitionId)
                .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.CallStatus)
                .WithMany(e => e.CandidateApplications)
                .HasForeignKey(e => e.CallStatusId)
                .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.ScreeningStatus)
                .WithMany(e => e.CandidateApplications)
                .HasForeignKey(e => e.ScreeningStatusId)
                .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PipelineStage)
                .WithMany(e => e.CandidateApplications)
                .HasForeignKey(e => e.StageId)
                .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.CreatedByUser)
                .WithMany()
                .HasForeignKey(e => e.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.ModifiedByUser)
                .WithMany()
                .HasForeignKey(e => e.ModifiedBy)
                .OnDelete(DeleteBehavior.Restrict);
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
            modelBuilder.Entity<StatusHistory>(entity =>
            {
                entity.HasOne(e => e.CandidateApplication)
                .WithMany()
                .HasForeignKey(e => e.ApplicationId)
                .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.ChangedByUser)
                .WithMany()
                .HasForeignKey(e => e.ChangedBy)
                .OnDelete(DeleteBehavior.Restrict);
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}
