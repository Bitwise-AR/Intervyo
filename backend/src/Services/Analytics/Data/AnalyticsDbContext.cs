using AnalyticsService.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AnalyticsService.Data;

public class AnalyticsDbContext : DbContext
{
    public AnalyticsDbContext(DbContextOptions<AnalyticsDbContext> options) : base(options) { }

    public DbSet<UserPerformance> UserPerformances => Set<UserPerformance>();
    public DbSet<TopicStat> TopicStats => Set<TopicStat>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserPerformance>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.UserId).IsUnique();
        });

        modelBuilder.Entity<TopicStat>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.TopicName).IsRequired().HasMaxLength(100);
            e.HasIndex(t => new { t.UserId, t.TopicName }).IsUnique();
        });

        modelBuilder.Entity<ActivityLog>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.ActivityType).IsRequired().HasMaxLength(50);
            e.Property(a => a.Description).HasMaxLength(500);
            e.HasIndex(a => a.UserId);
            e.HasIndex(a => a.Timestamp);
        });
    }
}
