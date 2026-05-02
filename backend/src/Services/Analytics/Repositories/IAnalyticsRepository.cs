using AnalyticsService.DTOs;

namespace AnalyticsService.Repositories;

public interface IAnalyticsRepository
{
    Task<UserPerformanceDto?> GetPerformanceAsync(Guid userId);
    Task<List<TopicStatDto>> GetTopicStatsAsync(Guid userId);
    Task RecordAttemptAsync(RecordAttemptRequest request);
    Task LogActivityAsync(LogActivityRequest request);
    Task<List<ActivityLogDto>> GetActivityLogsAsync(Guid userId, int count = 50);
    Task<List<ActivityLogDto>> GetRecentActivityLogsAsync(int count = 50);
}
