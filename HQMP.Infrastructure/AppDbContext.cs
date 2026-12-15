using HQMP.Domain;
using Microsoft.EntityFrameworkCore;

namespace HQMP.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<MatchingJob> MatchingJobs => Set<MatchingJob>();
    public DbSet<MatchResult> MatchResults => Set<MatchResult>();
    public DbSet<ReviewItem> ReviewQueue => Set<ReviewItem>();
    public DbSet<EvaluationRun> EvaluationRuns => Set<EvaluationRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Question>().HasIndex(x => x.NormalizedText);
        modelBuilder.Entity<MatchingJob>().HasIndex(x => x.Status);
        modelBuilder.Entity<MatchResult>().HasIndex(x => x.JobId);
        modelBuilder.Entity<ReviewItem>().HasIndex(x => x.Status);
    }
}
