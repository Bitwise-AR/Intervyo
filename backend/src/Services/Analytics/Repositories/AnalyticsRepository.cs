using AnalyticsService.Data;
using AnalyticsService.DTOs;
using AnalyticsService.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AnalyticsService.Repositories;

public class AnalyticsRepository : IAnalyticsRepository
{
    private readonly AnalyticsDbContext _context;

    public AnalyticsRepository(AnalyticsDbContext context)
    {
        _context = context;
    }

    public async Task<UserPerformanceDto?> GetPerformanceAsync(Guid userId)
    {
        var perf = await _context.UserPerformances.FirstOrDefaultAsync(p => p.UserId == userId);
        if (perf == null) return null;

        return new UserPerformanceDto
        {
            UserId = perf.UserId,
            TotalAttempts = perf.TotalAttempts,
            AverageScore = perf.AverageScore,
            LastActiveAt = perf.LastActiveAt
        };
    }

    public async Task<List<TopicStatDto>> GetTopicStatsAsync(Guid userId)
    {
        return await _context.TopicStats
            .Where(t => t.UserId == userId)
            .Select(t => new TopicStatDto
            {
                TopicName = t.TopicName,
                AttemptsCount = t.AttemptsCount,
                BestScore = t.BestScore,
                AverageScore = t.AverageScore
            })
            .ToListAsync();
    }

    public async Task RecordAttemptAsync(RecordAttemptRequest request)
    {
        // Update or create UserPerformance
        var perf = await _context.UserPerformances.FirstOrDefaultAsync(p => p.UserId == request.UserId);
        if (perf == null)
        {
            perf = new UserPerformance
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                TotalAttempts = 1,
                AverageScore = request.ScorePercentage,
                LastActiveAt = DateTime.UtcNow
            };
            _context.UserPerformances.Add(perf);
        }
        else
        {
            perf.AverageScore = ((perf.AverageScore * perf.TotalAttempts) + request.ScorePercentage) / (perf.TotalAttempts + 1);
            perf.TotalAttempts++;
            perf.LastActiveAt = DateTime.UtcNow;
        }

        // Update or create TopicStat
        var topicStat = await _context.TopicStats
            .FirstOrDefaultAsync(t => t.UserId == request.UserId && t.TopicName == request.TopicName);

        if (topicStat == null)
        {
            topicStat = new TopicStat
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                TopicName = request.TopicName,
                AttemptsCount = 1,
                BestScore = request.ScorePercentage,
                AverageScore = request.ScorePercentage
            };
            _context.TopicStats.Add(topicStat);
        }
        else
        {
            topicStat.AverageScore = ((topicStat.AverageScore * topicStat.AttemptsCount) + request.ScorePercentage) / (topicStat.AttemptsCount + 1);
            topicStat.AttemptsCount++;
            if (request.ScorePercentage > topicStat.BestScore)
                topicStat.BestScore = request.ScorePercentage;
        }

        await _context.SaveChangesAsync();
    }

    public async Task LogActivityAsync(LogActivityRequest request)
    {
        _context.ActivityLogs.Add(new ActivityLog
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            ActivityType = request.ActivityType,
            Description = request.Description,
            Timestamp = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();
    }

    public async Task<List<ActivityLogDto>> GetActivityLogsAsync(Guid userId, int count = 50)
    {
        return await _context.ActivityLogs
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.Timestamp)
            .Take(count)
            .Select(a => new ActivityLogDto
            {
                Id = a.Id,
                ActivityType = a.ActivityType,
                Description = a.Description,
                Timestamp = a.Timestamp
            })
            .ToListAsync();
    }

    public async Task<List<ActivityLogDto>> GetRecentActivityLogsAsync(int count = 50)
    {
        return await _context.ActivityLogs
            .OrderByDescending(a => a.Timestamp)
            .Take(count)
            .Select(a => new ActivityLogDto
            {
                Id = a.Id,
                UserId = a.UserId,
                ActivityType = a.ActivityType,
                Description = a.Description,
                Timestamp = a.Timestamp
            })
            .ToListAsync();
    }
}
