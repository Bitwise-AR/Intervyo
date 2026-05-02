using AssessmentService.DTOs;

namespace AssessmentService.Repositories;

public interface IAssessmentRepository
{
    // Topics
    Task<List<TopicDto>> GetTopicsAsync(bool includeInactive = false);
    Task<TopicDto?> GetTopicByIdAsync(Guid id);
    Task<TopicDto> CreateTopicAsync(CreateTopicRequest request);
    Task<TopicDto> UpdateTopicAsync(Guid id, UpdateTopicRequest request);
    Task<TopicDto> SetTopicActiveAsync(Guid id, bool isActive);
    Task DeleteTopicAsync(Guid id);
    Task<TopicStatsDto> GetTopicStatsAsync(Guid id);

    // Questions
    Task<List<QuestionDto>> GetQuestionsByTopicAsync(Guid topicId);
    Task<QuestionDto> CreateQuestionAsync(CreateQuestionRequest request);
    Task<QuestionDto> UpdateQuestionAsync(Guid id, UpdateQuestionRequest request);
    Task DeleteQuestionAsync(Guid id);

    // Attempts
    Task<int> GetAttemptCountByUserAsync(Guid userId);
    Task<Guid> StartAttemptAsync(StartAttemptRequest request, int totalQuestions);
    Task<AttemptResultDto> SubmitAttemptAsync(Guid attemptId, SubmitAttemptRequest request);
    Task<AttemptResultDto?> GetAttemptResultAsync(Guid attemptId);
    Task<List<AttemptResultDto>> GetAttemptResultsByUserAsync(Guid userId);
}
