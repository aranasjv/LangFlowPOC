using LangflowGitLabReview.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LangflowGitLabReview.Api.Infrastructure;

public sealed class ReviewAuditDbContext(DbContextOptions<ReviewAuditDbContext> options) : DbContext(options)
{
    public DbSet<ReviewAudit> Audits => Set<ReviewAudit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ReviewAudit>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ProjectName).HasMaxLength(256);
            entity.Property(e => e.CommitSha).HasMaxLength(64);
            entity.HasIndex(e => e.Timestamp);
        });
    }
}
