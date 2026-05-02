using AssessmentService.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssessmentService.Data;

public class AssessmentDbContext : DbContext
{
    public AssessmentDbContext(DbContextOptions<AssessmentDbContext> options) : base(options) { }

    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Option> Options => Set<Option>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<AttemptAnswer> AttemptAnswers => Set<AttemptAnswer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Topic>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Name).IsRequired().HasMaxLength(100);
            e.Property(t => t.IsActive).HasDefaultValue(true);
            e.HasIndex(t => t.Name).IsUnique();
        });

        modelBuilder.Entity<Question>(e =>
        {
            e.HasKey(q => q.Id);
            e.Property(q => q.Text).IsRequired().HasMaxLength(1000);
            e.HasOne(q => q.Topic).WithMany(t => t.Questions).HasForeignKey(q => q.TopicId);
        });

        modelBuilder.Entity<Option>(e =>
        {
            e.HasKey(o => o.Id);
            e.Property(o => o.Text).IsRequired().HasMaxLength(500);
            e.HasOne(o => o.Question).WithMany(q => q.Options).HasForeignKey(o => o.QuestionId);
        });

        modelBuilder.Entity<QuizAttempt>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.ProctorNotes).HasMaxLength(1000);
            e.HasOne(a => a.Topic).WithMany(t => t.QuizAttempts).HasForeignKey(a => a.TopicId);
            e.HasIndex(a => a.UserId);
        });

        modelBuilder.Entity<AttemptAnswer>(e =>
        {
            e.HasKey(a => a.Id);
            e.HasOne(a => a.Attempt).WithMany(qa => qa.Answers).HasForeignKey(a => a.AttemptId);
        });
    }
}
