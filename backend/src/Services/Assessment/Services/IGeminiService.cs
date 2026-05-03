using AssessmentService.DTOs;

namespace AssessmentService.Services;

public interface IGeminiService
{
    Task<List<CreateQuestionRequest>> GenerateMultipleChoiceQuestionsAsync(string role, string skills, int count, Guid topicId);
}
