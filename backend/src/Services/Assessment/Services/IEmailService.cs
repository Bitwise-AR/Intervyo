namespace AssessmentService.Services;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
    Task SendTestScorecardEmailAsync(string to, string userName, string topicName, int score, int totalQuestions, double percentage, bool isPassed);
}
