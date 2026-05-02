namespace AnalyticsService.Models.Entities;

public class UserPerformance
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public int TotalAttempts { get; set; }
    public double AverageScore { get; set; }
    public DateTime LastActiveAt { get; set; } = DateTime.UtcNow;
}
