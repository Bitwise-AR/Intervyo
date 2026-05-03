using InterviewService.DTOs;

namespace InterviewService.Services;

public interface IInterviewService
{
    Task<SessionDto> CreateSessionAsync(CreateSessionRequest request);
    Task<SessionDto> CreateCustomSessionAsync(Guid userId, string targetRole, string resumeText);
    Task<SessionDto?> GetSessionByIdAsync(Guid sessionId);
    Task<List<SessionDto>> GetSessionsByUserAsync(Guid userId);
    Task<InterviewResponseDto> SubmitResponseAsync(Guid sessionId, SubmitResponseRequest request);
    Task<InterviewFeedbackDto> AddFeedbackAsync(Guid sessionId, AddFeedbackRequest request);
}
