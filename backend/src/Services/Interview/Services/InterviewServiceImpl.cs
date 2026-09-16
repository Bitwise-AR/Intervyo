using InterviewService.DTOs;
using InterviewService.Exceptions;
using InterviewService.Repositories;

namespace InterviewService.Services;

public class InterviewServiceImpl : IInterviewService
{
    private readonly IInterviewRepository _repository;
    private readonly IGeminiService _geminiService;
    private readonly IIdentityClient _identityClient;

    public InterviewServiceImpl(IInterviewRepository repository, IGeminiService geminiService, IIdentityClient identityClient)
    {
        _repository = repository;
        _geminiService = geminiService;
        _identityClient = identityClient;
    }

    public async Task<SessionDto> CreateSessionAsync(CreateSessionRequest request)
    {
        await _identityClient.DeductCreditsAsync(request.UserId, 10);

        if (request.Questions.Count == 0)
        {
            var generatedQuestions = await _geminiService.GenerateMockQuestionsAsync(request.TopicName, 5);
            request.Questions.AddRange(generatedQuestions);
        }

        if (request.Questions.Count == 0)
            throw new ValidationException("At least one question is required.");

        return await _repository.CreateSessionAsync(request);
    }

    public async Task<SessionDto> CreateCustomSessionAsync(Guid userId, string targetRole, string resumeText)
    {
        
        await _identityClient.DeductCreditsAsync(userId, 10);

        
        var questions = await _geminiService.GenerateCustomQuestionsAsync(targetRole, resumeText, 5);

        
        var request = new CreateSessionRequest
        {
            UserId = userId,
            TopicName = $"Custom Mock Interview: {targetRole}",
            ScheduledAt = DateTime.UtcNow,
            Questions = questions
        };

        
        return await _repository.CreateSessionAsync(request);
    }

    public async Task<SessionDto?> GetSessionByIdAsync(Guid sessionId)
    {
        return await _repository.GetSessionByIdAsync(sessionId);
    }

    public async Task<List<SessionDto>> GetSessionsByUserAsync(Guid userId)
    {
        return await _repository.GetSessionsByUserAsync(userId);
    }

    public async Task<InterviewResponseDto> SubmitResponseAsync(Guid sessionId, SubmitResponseRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ResponseText))
            throw new ValidationException("Response text cannot be empty.");

        return await _repository.SubmitResponseAsync(sessionId, request);
    }

    public async Task<InterviewFeedbackDto> AddFeedbackAsync(Guid sessionId, AddFeedbackRequest request)
    {
        if (request.OverallRating < 1 || request.OverallRating > 5)
            throw new ValidationException("Rating must be between 1 and 5.");

        return await _repository.AddFeedbackAsync(sessionId, request);
    }
}
