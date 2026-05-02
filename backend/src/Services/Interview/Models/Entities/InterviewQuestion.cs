namespace InterviewService.Models.Entities;

public class InterviewQuestion
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public int OrderIndex { get; set; }

    public InterviewSession Session { get; set; } = null!;
}
