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

            base.OnModelCreating(modelBuilder);
        }
    }
}
