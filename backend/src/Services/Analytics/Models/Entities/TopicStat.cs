namespace AnalyticsService.Models.Entities;

public class TopicStat
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public int AttemptsCount { get; set; }
    public double BestScore { get; set; }
    public double AverageScore { get; set; }
}
