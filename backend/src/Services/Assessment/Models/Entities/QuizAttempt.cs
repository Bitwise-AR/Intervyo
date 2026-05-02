namespace AssessmentService.Models.Entities;

public class QuizAttempt
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid TopicId { get; set; }
    public int Score { get; set; }
    public int TotalQuestions { get; set; }
    public int ProctorWarnings { get; set; }
    public bool AutoSubmittedByProctor { get; set; }
    public string ProctorNotes { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }

    public Topic Topic { get; set; } = null!;
    public ICollection<AttemptAnswer> Answers { get; set; } = new List<AttemptAnswer>();
}
