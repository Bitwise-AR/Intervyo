using AssessmentService.DTOs;
using AssessmentService.Repositories;

namespace AssessmentService.Services;

public class AssessmentServiceImpl : IAssessmentService
{
    private const int FreeAttemptLimit = 2;

    private readonly IAssessmentRepository _repository;
    private readonly ISubscriptionClient _subscriptionClient;
    private readonly IEmailService _emailService;
    private readonly ILogger<AssessmentServiceImpl> _logger;

    public AssessmentServiceImpl(
        IAssessmentRepository repository,
        ISubscriptionClient subscriptionClient,
        IEmailService emailService,
        ILogger<AssessmentServiceImpl> logger)
    {
        _repository = repository;
        _subscriptionClient = subscriptionClient;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<List<TopicDto>> GetTopicsAsync(bool includeInactive = false)
    {
        return await _repository.GetTopicsAsync(includeInactive);
    }

    public async Task<TopicDto> GetTopicAsync(Guid id)
    {
        return await _repository.GetTopicByIdAsync(id)
            ?? throw new KeyNotFoundException($"Topic {id} not found.");
    }

    public async Task<TopicDto> CreateTopicAsync(CreateTopicRequest request)
    {
        _logger.LogInformation("Creating topic: {TopicName}", request.Name);
        return await _repository.CreateTopicAsync(request);
    }

    public async Task<TopicDto> UpdateTopicAsync(Guid id, UpdateTopicRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new InvalidOperationException("Topic name is required.");

        _logger.LogInformation("Updating topic: {TopicId}", id);
        return await _repository.UpdateTopicAsync(id, request);
    }

    public async Task<TopicDto> SetTopicActiveAsync(Guid id, bool isActive)
    {
        _logger.LogInformation("Setting topic {TopicId} active state to {IsActive}", id, isActive);
        return await _repository.SetTopicActiveAsync(id, isActive);
    }

    public async Task DeleteTopicAsync(Guid id)
    {
        _logger.LogInformation("Deleting topic: {TopicId}", id);
        await _repository.DeleteTopicAsync(id);
    }

    public async Task<TopicStatsDto> GetTopicStatsAsync(Guid id)
    {
        return await _repository.GetTopicStatsAsync(id);
    }

    public async Task<List<QuestionDto>> GetQuestionsByTopicAsync(Guid topicId)
    {
        var topic = await _repository.GetTopicByIdAsync(topicId)
            ?? throw new KeyNotFoundException($"Topic {topicId} not found.");
        return await _repository.GetQuestionsByTopicAsync(topicId);
    }

    public async Task<QuestionDto> CreateQuestionAsync(CreateQuestionRequest request)
    {
        var topic = await _repository.GetTopicByIdAsync(request.TopicId)
            ?? throw new KeyNotFoundException($"Topic {request.TopicId} not found.");

        if (request.Options.Count < 2)
            throw new InvalidOperationException("A question must have at least 2 options.");

        if (!request.Options.Any(o => o.IsCorrect))
            throw new InvalidOperationException("A question must have at least one correct option.");

        return await _repository.CreateQuestionAsync(request);
    }

    public async Task<QuestionDto> UpdateQuestionAsync(Guid id, UpdateQuestionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            throw new InvalidOperationException("Question text is required.");

        if (request.Options.Count < 2)
            throw new InvalidOperationException("A question must have at least 2 options.");

        if (!request.Options.Any(o => o.IsCorrect))
            throw new InvalidOperationException("A question must have at least one correct option.");

        return await _repository.UpdateQuestionAsync(id, request);
    }

    public async Task DeleteQuestionAsync(Guid id)
    {
        await _repository.DeleteQuestionAsync(id);
    }

    public async Task<Guid> StartAttemptAsync(StartAttemptRequest request)
    {
        var attemptCount = await _repository.GetAttemptCountByUserAsync(request.UserId);
        if (attemptCount >= FreeAttemptLimit)
        {
            var hasSubscription = await _subscriptionClient.HasActiveSubscriptionAsync(request.UserId);
            if (!hasSubscription)
                throw new InvalidOperationException("Free assessment limit reached. Please subscribe to continue taking tests.");
        }

        var questions = await _repository.GetQuestionsByTopicAsync(request.TopicId);
        if (questions.Count == 0)
            throw new InvalidOperationException("No questions available for this topic.");

        return await _repository.StartAttemptAsync(request, questions.Count);
    }

    public async Task<AttemptResultDto> SubmitAttemptAsync(Guid attemptId, SubmitAttemptRequest request)
    {
        var result = await _repository.SubmitAttemptAsync(attemptId, request);

        // Send test scorecard email
        try
        {
            bool isPassed = result.Percentage >= 50;
            _logger.LogInformation("Sending test scorecard email to {UserEmail} for topic {TopicName}", request.UserEmail, result.TopicName);
            
            await _emailService.SendTestScorecardEmailAsync(
                to: request.UserEmail,
                userName: request.UserName,
                topicName: result.TopicName,
                score: result.Score,
                totalQuestions: result.TotalQuestions,
                percentage: result.Percentage,
                isPassed: isPassed
            );
            
            _logger.LogInformation("Test scorecard email sent successfully to {UserEmail}", request.UserEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send test scorecard email to {UserEmail}: {Message}", request.UserEmail, ex.Message);
            // Don't throw - submission is already successful, email failure shouldn't block response
        }

        return result;
    }

    public async Task<AttemptResultDto?> GetAttemptResultAsync(Guid attemptId)
    {
        return await _repository.GetAttemptResultAsync(attemptId);
    }

    public async Task<List<AttemptResultDto>> GetAttemptResultsByUserAsync(Guid userId)
    {
        return await _repository.GetAttemptResultsByUserAsync(userId);
    }
}
