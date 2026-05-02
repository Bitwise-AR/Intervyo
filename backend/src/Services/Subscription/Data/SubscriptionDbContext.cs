using Microsoft.EntityFrameworkCore;
using SubscriptionService.Models.Entities;

namespace SubscriptionService.Data;

public class SubscriptionDbContext : DbContext
{
    public SubscriptionDbContext(DbContextOptions<SubscriptionDbContext> options) : base(options) { }

    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Plan>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).IsRequired().HasMaxLength(50);
            e.HasIndex(p => p.Name).IsUnique();
            e.Property(p => p.Price).HasColumnType("decimal(10,2)");
        });

        modelBuilder.Entity<Subscription>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasOne(s => s.Plan).WithMany(p => p.Subscriptions).HasForeignKey(s => s.PlanId);
            e.HasIndex(s => s.UserId);
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Amount).HasColumnType("decimal(10,2)");
            e.Property(p => p.Status).IsRequired().HasMaxLength(20);
            e.HasOne(p => p.Subscription).WithOne(s => s.Payment).HasForeignKey<Payment>(p => p.SubscriptionId);
        });

        // Seed plans
        var freePlanId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var premiumMonthlyPlanId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var premiumYearlyPlanId = Guid.Parse("55555555-5555-5555-5555-555555555555");

        modelBuilder.Entity<Plan>().HasData(
            new Plan
            {
                Id = freePlanId,
                Name = "Free",
                Price = 0m,
                DurationDays = 30,
                Features = "[\"5 assessments/month\",\"Basic analytics\"]",
                StripePriceId = null
            },
            new Plan
            {
                Id = premiumMonthlyPlanId,
                Name = "Premium Monthly",
                Price = 499m,
                DurationDays = 30,
                Features = "[\"Unlimited assessments\",\"Mock interviews\",\"Detailed analytics\",\"Priority support\"]",
                StripePriceId = "price_mock_premium_monthly"
            },
            new Plan
            {
                Id = premiumYearlyPlanId,
                Name = "Premium Yearly",
                Price = 4999m,
                DurationDays = 365,
                Features = "[\"Unlimited assessments\",\"Mock interviews\",\"Detailed analytics\",\"Priority support\"]",
                StripePriceId = "price_mock_premium_yearly"
            }
        );
    }
}
