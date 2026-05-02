namespace InterviewService.Models.Entities;

public class InterviewResponse
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public Guid QuestionId { get; set; }
    public string ResponseText { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    public InterviewSession Session { get; set; } = null!;
}
