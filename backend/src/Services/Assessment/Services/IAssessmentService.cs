using AssessmentService.DTOs;

namespace AssessmentService.Services;

public interface IAssessmentService
{
    Task<List<TopicDto>> GetTopicsAsync(bool includeInactive = false);
    Task<TopicDto> GetTopicAsync(Guid id);
    Task<TopicDto> CreateTopicAsync(CreateTopicRequest request);
    Task<TopicDto> UpdateTopicAsync(Guid id, UpdateTopicRequest request);
    Task<TopicDto> SetTopicActiveAsync(Guid id, bool isActive);
    Task DeleteTopicAsync(Guid id);
    Task<TopicStatsDto> GetTopicStatsAsync(Guid id);
    Task<List<QuestionDto>> GetQuestionsByTopicAsync(Guid topicId);
    Task<QuestionDto> CreateQuestionAsync(CreateQuestionRequest request);
    Task<QuestionDto> UpdateQuestionAsync(Guid id, UpdateQuestionRequest request);
    Task DeleteQuestionAsync(Guid id);
    Task<Guid> StartAttemptAsync(StartAttemptRequest request);
    Task<AttemptResultDto> SubmitAttemptAsync(Guid attemptId, SubmitAttemptRequest request);
    Task<AttemptResultDto?> GetAttemptResultAsync(Guid attemptId);
    Task<List<AttemptResultDto>> GetAttemptResultsByUserAsync(Guid userId);
}
