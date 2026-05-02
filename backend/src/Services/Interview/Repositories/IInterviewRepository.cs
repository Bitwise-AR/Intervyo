using InterviewService.DTOs;

namespace InterviewService.Repositories;

public interface IInterviewRepository
{
    Task<SessionDto> CreateSessionAsync(CreateSessionRequest request);
    Task<SessionDto?> GetSessionByIdAsync(Guid sessionId);
    Task<List<SessionDto>> GetSessionsByUserAsync(Guid userId);
    Task<InterviewResponseDto> SubmitResponseAsync(Guid sessionId, SubmitResponseRequest request);
    Task<InterviewFeedbackDto> AddFeedbackAsync(Guid sessionId, AddFeedbackRequest request);
}
