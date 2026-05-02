namespace InterviewService.Models.Entities;

public class InterviewSession
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public string Status { get; set; } = "Scheduled"; // Scheduled, InProgress, Completed
    public DateTime ScheduledAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public ICollection<InterviewQuestion> Questions { get; set; } = new List<InterviewQuestion>();
    public ICollection<InterviewResponse> Responses { get; set; } = new List<InterviewResponse>();
    public InterviewFeedback? Feedback { get; set; }
}
