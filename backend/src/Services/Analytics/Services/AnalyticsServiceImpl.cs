using AnalyticsService.DTOs;
using AnalyticsService.Repositories;

namespace AnalyticsService.Services;

public class AnalyticsServiceImpl : IAnalyticsService
{
    private readonly IAnalyticsRepository _repository;

    public AnalyticsServiceImpl(IAnalyticsRepository repository)
    {
        _repository = repository;
    }

    public Task<UserPerformanceDto?> GetPerformanceAsync(Guid userId) => _repository.GetPerformanceAsync(userId);

    public Task<List<TopicStatDto>> GetTopicStatsAsync(Guid userId) => _repository.GetTopicStatsAsync(userId);

    public Task RecordAttemptAsync(RecordAttemptRequest request) => _repository.RecordAttemptAsync(request);

    public Task LogActivityAsync(LogActivityRequest request) => _repository.LogActivityAsync(request);

    public Task<List<ActivityLogDto>> GetActivityLogsAsync(Guid userId) => _repository.GetActivityLogsAsync(userId);

    public Task<List<ActivityLogDto>> GetRecentActivityLogsAsync() => _repository.GetRecentActivityLogsAsync();
}
