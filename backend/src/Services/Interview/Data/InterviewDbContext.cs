using InterviewService.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InterviewService.Data;

public class InterviewDbContext : DbContext
{
    public InterviewDbContext(DbContextOptions<InterviewDbContext> options) : base(options) { }

    public DbSet<InterviewSession> InterviewSessions => Set<InterviewSession>();
    public DbSet<InterviewQuestion> InterviewQuestions => Set<InterviewQuestion>();
    public DbSet<InterviewResponse> InterviewResponses => Set<InterviewResponse>();
    public DbSet<InterviewFeedback> InterviewFeedbacks => Set<InterviewFeedback>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<InterviewSession>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.TopicName).IsRequired().HasMaxLength(100);
            e.Property(s => s.Status).IsRequired().HasMaxLength(20);
            e.HasIndex(s => s.UserId);
        });

        modelBuilder.Entity<InterviewQuestion>(e =>
        {
            e.HasKey(q => q.Id);
            e.Property(q => q.QuestionText).IsRequired().HasMaxLength(1000);
            e.HasOne(q => q.Session).WithMany(s => s.Questions).HasForeignKey(q => q.SessionId);
        });

        modelBuilder.Entity<InterviewResponse>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.ResponseText).IsRequired().HasMaxLength(5000);
            e.HasOne(r => r.Session).WithMany(s => s.Responses).HasForeignKey(r => r.SessionId);
        });

        modelBuilder.Entity<InterviewFeedback>(e =>
        {
            e.HasKey(f => f.Id);
            e.Property(f => f.Comments).HasMaxLength(2000);
            e.HasOne(f => f.Session).WithOne(s => s.Feedback).HasForeignKey<InterviewFeedback>(f => f.SessionId);
        });
    }
}
