using InterviewService.DTOs;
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
            throw new InvalidOperationException("At least one question is required.");

        return await _repository.CreateSessionAsync(request);
    }

    public async Task<SessionDto> CreateCustomSessionAsync(Guid userId, string targetRole, string resumeText)
    {
        // 1. Deduct credits
        await _identityClient.DeductCreditsAsync(userId, 10);

        // 2. Generate questions via AI
        var questions = await _geminiService.GenerateCustomQuestionsAsync(targetRole, resumeText, 5);

        // 3. Prepare session request
        var request = new CreateSessionRequest
        {
            UserId = userId,
            TopicName = $"Custom Mock Interview: {targetRole}",
            ScheduledAt = DateTime.UtcNow,
            Questions = questions
        };

        // 4. Create session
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
            throw new InvalidOperationException("Response text cannot be empty.");

        return await _repository.SubmitResponseAsync(sessionId, request);
    }

    public async Task<InterviewFeedbackDto> AddFeedbackAsync(Guid sessionId, AddFeedbackRequest request)
    {
        if (request.OverallRating < 1 || request.OverallRating > 5)
            throw new InvalidOperationException("Rating must be between 1 and 5.");

        return await _repository.AddFeedbackAsync(sessionId, request);
    }
}
