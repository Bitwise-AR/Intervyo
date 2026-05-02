using AnalyticsService.DTOs;

namespace AnalyticsService.Services;

public interface IAnalyticsService
{
    Task<UserPerformanceDto?> GetPerformanceAsync(Guid userId);
    Task<List<TopicStatDto>> GetTopicStatsAsync(Guid userId);
    Task RecordAttemptAsync(RecordAttemptRequest request);
    Task LogActivityAsync(LogActivityRequest request);
    Task<List<ActivityLogDto>> GetActivityLogsAsync(Guid userId);
    Task<List<ActivityLogDto>> GetRecentActivityLogsAsync();
}
