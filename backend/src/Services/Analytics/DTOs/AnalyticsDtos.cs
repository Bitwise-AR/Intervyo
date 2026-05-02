namespace AnalyticsService.DTOs;

public class UserPerformanceDto
{
    public Guid UserId { get; set; }
    public int TotalAttempts { get; set; }
    public double AverageScore { get; set; }
    public DateTime LastActiveAt { get; set; }
}

public class TopicStatDto
{
    public string TopicName { get; set; } = string.Empty;
    public int AttemptsCount { get; set; }
    public double BestScore { get; set; }
    public double AverageScore { get; set; }
}

public class LogActivityRequest
{
    public Guid UserId { get; set; }
    public string ActivityType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class RecordAttemptRequest
{
    public Guid UserId { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public double ScorePercentage { get; set; }
}

public class ActivityLogDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string ActivityType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
