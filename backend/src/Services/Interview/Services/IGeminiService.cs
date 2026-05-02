using InterviewService.DTOs;

namespace InterviewService.Services;

public interface IGeminiService
{
    Task<List<CreateInterviewQuestionRequest>> GenerateMockQuestionsAsync(string topicName, int count = 3);
    Task<string> GenerateFeedbackAsync(string topicName, List<InterviewQuestionDto> questions, List<InterviewResponseDto> responses);
}
