using AnalyticsService.DTOs;
using AnalyticsService.Services;
using Microsoft.AspNetCore.Mvc;

namespace AnalyticsService.Controllers;

[ApiController]
[Route("api/analytics")]
public class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _service;
    private readonly ILogger<AnalyticsController> _logger;

    public AnalyticsController(IAnalyticsService service, ILogger<AnalyticsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet("performance/{userId}")]
    public async Task<ActionResult<UserPerformanceDto>> GetPerformance(Guid userId)
    {
        _logger.LogInformation("Fetching performance for user {UserId}", userId);
        var perf = await _service.GetPerformanceAsync(userId);
        if (perf == null)
        {
            _logger.LogWarning("No performance data found for user {UserId}", userId);
            return NotFound("No performance data found.");
        }
        return Ok(perf);
    }

    [HttpGet("topics/{userId}")]
    public async Task<ActionResult<List<TopicStatDto>>> GetTopicStats(Guid userId)
    {
        _logger.LogInformation("Fetching topic stats for user {UserId}", userId);
        return Ok(await _service.GetTopicStatsAsync(userId));
    }

    [HttpPost("record-attempt")]
    public async Task<ActionResult> RecordAttempt([FromBody] RecordAttemptRequest request)
    {
        _logger.LogInformation("Recording attempt for user {UserId}", request.UserId);
        await _service.RecordAttemptAsync(request);
        _logger.LogInformation("Attempt recorded for user {UserId}", request.UserId);
        return Ok(new { message = "Attempt recorded." });
    }

    [HttpPost("log")]
    public async Task<ActionResult> LogActivity([FromBody] LogActivityRequest request)
    {
        _logger.LogInformation("Logging activity for user {UserId}", request.UserId);
        await _service.LogActivityAsync(request);
        _logger.LogInformation("Activity logged for user {UserId}", request.UserId);
        return Ok(new { message = "Activity logged." });
    }

    [HttpGet("activity/{userId}")]
    public async Task<ActionResult<List<ActivityLogDto>>> GetActivity(Guid userId)
    {
        _logger.LogInformation("Fetching activity logs for user {UserId}", userId);
        return Ok(await _service.GetActivityLogsAsync(userId));
    }

    [HttpGet("activity")]
    public async Task<ActionResult<List<ActivityLogDto>>> GetRecentActivity()
    {
        _logger.LogInformation("Fetching recent activity logs");
        return Ok(await _service.GetRecentActivityLogsAsync());
    }
}
