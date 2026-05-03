using InterviewService.DTOs;
using InterviewService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InterviewService.Controllers;

[Authorize]
[ApiController]
[Route("api/interviews")]
public class InterviewController : ControllerBase
{
    private readonly IInterviewService _service;
    private readonly ILogger<InterviewController> _logger;

    public InterviewController(IInterviewService service, ILogger<InterviewController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpPost("sessions")]
    public async Task<ActionResult<SessionDto>> CreateSession([FromBody] CreateSessionRequest request)
    {
        _logger.LogInformation("Creating interview session for user {UserId}", request.UserId);
        var session = await _service.CreateSessionAsync(request);
        _logger.LogInformation("Interview session created: {SessionId}", session.Id);
        return CreatedAtAction(nameof(GetSession), new { sessionId = session.Id }, session);
    }

    [HttpPost("custom-session")]
    public async Task<ActionResult<SessionDto>> GenerateCustomSession([FromForm] CreateCustomSessionRequest request, [FromQuery] Guid userId)
    {
        _logger.LogInformation("Generating custom interview session for user {UserId}, Role {Role}", userId, request.TargetRole);
        
        if (request.Resume == null || request.Resume.Length == 0)
        {
            return BadRequest(new { message = "Resume file is required." });
        }

        try
        {
            // 1. Extract text from resume
            var resumeText = await ResumeParser.ExtractTextAsync(request.Resume);
            
            // 2. Create custom session
            var session = await _service.CreateCustomSessionAsync(userId, request.TargetRole, resumeText);
            
            _logger.LogInformation("Custom interview session created: {SessionId}", session.Id);
            return CreatedAtAction(nameof(GetSession), new { sessionId = session.Id }, session);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate custom session for user {UserId}", userId);
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpGet("sessions/{sessionId}")]
    public async Task<ActionResult<SessionDto>> GetSession(Guid sessionId)
    {
        _logger.LogInformation("Fetching session {SessionId}", sessionId);
        var session = await _service.GetSessionByIdAsync(sessionId);
        if (session == null)
        {
            _logger.LogWarning("Session {SessionId} not found", sessionId);
            return NotFound();
        }
        return Ok(session);
    }

    [HttpGet("sessions/user/{userId}")]
    public async Task<ActionResult<List<SessionDto>>> GetUserSessions(Guid userId)
    {
        _logger.LogInformation("Fetching sessions for user {UserId}", userId);
        return Ok(await _service.GetSessionsByUserAsync(userId));
    }

    [HttpPost("sessions/{sessionId}/responses")]
    public async Task<ActionResult<InterviewResponseDto>> SubmitResponse(Guid sessionId, [FromBody] SubmitResponseRequest request)
    {
        _logger.LogInformation("Submitting response for session {SessionId}", sessionId);
        var response = await _service.SubmitResponseAsync(sessionId, request);
        _logger.LogInformation("Response submitted for session {SessionId}", sessionId);
        return Created(string.Empty, response);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("sessions/{sessionId}/feedback")]
    public async Task<ActionResult<InterviewFeedbackDto>> AddFeedback(Guid sessionId, [FromBody] AddFeedbackRequest request)
    {
        _logger.LogInformation("Adding feedback for session {SessionId}", sessionId);
        var feedback = await _service.AddFeedbackAsync(sessionId, request);
        _logger.LogInformation("Feedback added for session {SessionId}", sessionId);
        return Created(string.Empty, feedback);
    }

    [HttpPost("sessions/{sessionId}/generate-feedback")]
    public async Task<ActionResult<InterviewFeedbackDto>> GenerateFeedback(Guid sessionId, [FromServices] IGeminiService geminiService)
    {
        _logger.LogInformation("Generating AI feedback for session {SessionId}", sessionId);
        var session = await _service.GetSessionByIdAsync(sessionId);
        if (session == null) return NotFound();

        var aiFeedbackText = await geminiService.GenerateFeedbackAsync(session.TopicName, session.Questions, session.Responses);

        var feedbackRequest = new AddFeedbackRequest
        {
            OverallRating = 4, // Auto default rating for AI feedback to pass validation
            Comments = aiFeedbackText
        };
        var feedback = await _service.AddFeedbackAsync(sessionId, feedbackRequest);
        _logger.LogInformation("AI Feedback added for session {SessionId}", sessionId);
        return Created(string.Empty, feedback);
    }
}
