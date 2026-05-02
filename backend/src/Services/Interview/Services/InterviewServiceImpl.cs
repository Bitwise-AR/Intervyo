using InterviewService.DTOs;
using InterviewService.Repositories;

namespace InterviewService.Services;

public class InterviewServiceImpl : IInterviewService
{
    private readonly IInterviewRepository _repository;
    private readonly IGeminiService _geminiService;

    public InterviewServiceImpl(IInterviewRepository repository, IGeminiService geminiService)
    {
        _repository = repository;
        _geminiService = geminiService;
    }

    public async Task<SessionDto> CreateSessionAsync(CreateSessionRequest request)
    {
        if (request.Questions.Count == 0)
        {
            var generatedQuestions = await _geminiService.GenerateMockQuestionsAsync(request.TopicName, 3);
            request.Questions.AddRange(generatedQuestions);
        }

        if (request.Questions.Count == 0)
            throw new InvalidOperationException("At least one question is required.");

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
