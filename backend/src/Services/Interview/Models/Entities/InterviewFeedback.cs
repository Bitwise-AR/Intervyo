namespace InterviewService.Models.Entities;

public class InterviewFeedback
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public int OverallRating { get; set; } // 1-5
    public string Comments { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public InterviewSession Session { get; set; } = null!;
}
