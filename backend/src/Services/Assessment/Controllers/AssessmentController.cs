using AssessmentService.DTOs;
using AssessmentService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssessmentService.Controllers;

[Authorize]
[ApiController]
[Route("api/assessments")]
public class AssessmentController : ControllerBase
{
    private readonly IAssessmentService _service;
    private readonly ILogger<AssessmentController> _logger;

    public AssessmentController(IAssessmentService service, ILogger<AssessmentController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpPost("custom-test")]
    public async Task<ActionResult<CustomAssessmentResponse>> GenerateCustomAssessment(
        [FromBody] CustomAssessmentRequest request,
        [FromServices] IGeminiService geminiService)
    {
        _logger.LogInformation("Generating custom assessment for user {UserId}, role {Role}", request.UserId, request.TargetRole);

        try
        {
            // 1. Create a Topic
            var topicName = $"Custom Test: {request.TargetRole}";
            var desc = $"Skills: {request.Skills}";
            var topic = await _service.CreateTopicAsync(new CreateTopicRequest { Name = topicName, Description = desc });

            // hide it from normal topic lists
            await _service.SetTopicActiveAsync(topic.Id, false); 

            // 2. Generate and Add Questions
            var createRequests = await geminiService.GenerateMultipleChoiceQuestionsAsync(request.TargetRole, request.Skills, request.NumberOfQuestions, topic.Id);
            
            var generatedQuestions = new List<QuestionDto>();
            foreach (var qRequest in createRequests)
            {
                var q = await _service.CreateQuestionAsync(qRequest);
                generatedQuestions.Add(q);
            }

            // 3. Start Attempt
            var attemptId = await _service.StartAttemptAsync(new StartAttemptRequest 
            {
                TopicId = topic.Id,
                UserId = request.UserId
            });

            _logger.LogInformation("Custom assessment generated. AttemptId: {AttemptId}", attemptId);

            return Ok(new CustomAssessmentResponse
            {
                AttemptId = attemptId,
                Questions = generatedQuestions
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Custom assessment generation failed for user {UserId}", request.UserId);
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpGet("topics")]
    public async Task<ActionResult<List<TopicDto>>> GetTopics()
    {
        _logger.LogInformation("Fetching assessment topics");
        return Ok(await _service.GetTopicsAsync(User.IsInRole("Admin")));
    }

    [HttpGet("topics/{topicId}")]
    public async Task<ActionResult<TopicDto>> GetTopic(Guid topicId)
    {
        _logger.LogInformation("Fetching assessment topic {TopicId}", topicId);
        return Ok(await _service.GetTopicAsync(topicId));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("topics")]
    public async Task<ActionResult<TopicDto>> CreateTopic([FromBody] CreateTopicRequest request)
    {
        _logger.LogInformation("Creating topic: {TopicName}", request.Name);
        var topic = await _service.CreateTopicAsync(request);
        _logger.LogInformation("Topic created: {TopicId}", topic.Id);
        return CreatedAtAction(nameof(GetTopics), new { id = topic.Id }, topic);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("topics/{topicId}")]
    public async Task<ActionResult<TopicDto>> UpdateTopic(Guid topicId, [FromBody] UpdateTopicRequest request)
    {
        _logger.LogInformation("Updating topic: {TopicId}", topicId);
        return Ok(await _service.UpdateTopicAsync(topicId, request));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("topics/{topicId}/deactivate")]
    public async Task<ActionResult<TopicDto>> DeactivateTopic(Guid topicId)
    {
        _logger.LogInformation("Deactivating topic: {TopicId}", topicId);
        return Ok(await _service.SetTopicActiveAsync(topicId, false));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("topics/{topicId}/activate")]
    public async Task<ActionResult<TopicDto>> ActivateTopic(Guid topicId)
    {
        _logger.LogInformation("Activating topic: {TopicId}", topicId);
        return Ok(await _service.SetTopicActiveAsync(topicId, true));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("topics/{topicId}")]
    public async Task<IActionResult> DeleteTopic(Guid topicId)
    {
        _logger.LogInformation("Deleting topic: {TopicId}", topicId);
        await _service.DeleteTopicAsync(topicId);
        return Ok(new { message = "Assessment deleted." });
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("topics/{topicId}/stats")]
    public async Task<ActionResult<TopicStatsDto>> GetTopicStats(Guid topicId)
    {
        _logger.LogInformation("Fetching stats for topic {TopicId}", topicId);
        return Ok(await _service.GetTopicStatsAsync(topicId));
    }

    [HttpGet("topics/{topicId}/questions")]
    public async Task<ActionResult<List<QuestionDto>>> GetQuestions(Guid topicId)
    {
        _logger.LogInformation("Fetching questions for topic {TopicId}", topicId);
        return Ok(await _service.GetQuestionsByTopicAsync(topicId));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("questions")]
    public async Task<ActionResult<QuestionDto>> CreateQuestion([FromBody] CreateQuestionRequest request)
    {
        _logger.LogInformation("Creating question for topic {TopicId}", request.TopicId);
        var question = await _service.CreateQuestionAsync(request);
        _logger.LogInformation("Question created: {QuestionId}", question.Id);
        return Created(string.Empty, question);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("questions/{questionId}")]
    public async Task<ActionResult<QuestionDto>> UpdateQuestion(Guid questionId, [FromBody] UpdateQuestionRequest request)
    {
        _logger.LogInformation("Updating question {QuestionId}", questionId);
        return Ok(await _service.UpdateQuestionAsync(questionId, request));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("questions/{questionId}")]
    public async Task<IActionResult> DeleteQuestion(Guid questionId)
    {
        _logger.LogInformation("Deleting question {QuestionId}", questionId);
        await _service.DeleteQuestionAsync(questionId);
        return Ok(new { message = "Question deleted." });
    }

    [HttpPost("attempts")]
    public async Task<ActionResult<object>> StartAttempt([FromBody] StartAttemptRequest request)
    {
        _logger.LogInformation("Starting attempt for user {UserId}, topic {TopicId}", request.UserId, request.TopicId);
        var attemptId = await _service.StartAttemptAsync(request);
        _logger.LogInformation("Attempt started: {AttemptId}", attemptId);
        return Created(string.Empty, new { AttemptId = attemptId });
    }

    [HttpPost("attempts/{attemptId}/submit")]
    public async Task<ActionResult<AttemptResultDto>> SubmitAttempt(Guid attemptId, [FromBody] SubmitAttemptRequest request)
    {
        // Note: request should include UserEmail and UserName for sending test scorecard emails
        _logger.LogInformation("Submitting attempt {AttemptId} for user {UserEmail}", attemptId, request.UserEmail);
        var result = await _service.SubmitAttemptAsync(attemptId, request);
        _logger.LogInformation("Attempt submitted: {AttemptId}", attemptId);
        return Ok(result);
    }

    [HttpGet("attempts/{attemptId}/result")]
    public async Task<ActionResult<AttemptResultDto>> GetResult(Guid attemptId)
    {
        _logger.LogInformation("Fetching result for attempt {AttemptId}", attemptId);
        var result = await _service.GetAttemptResultAsync(attemptId);
        if (result == null)
        {
            _logger.LogWarning("Result not found for attempt {AttemptId}", attemptId);
            return NotFound();
        }
        return Ok(result);
    }

    [HttpGet("attempts/user/{userId}/results")]
    public async Task<ActionResult<List<AttemptResultDto>>> GetResultsByUser(Guid userId)
    {
        _logger.LogInformation("Fetching assessment results for user {UserId}", userId);
        return Ok(await _service.GetAttemptResultsByUserAsync(userId));
    }
}
