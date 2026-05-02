namespace AssessmentService.Models.Entities;

public class Question
{
    public Guid Id { get; set; }
    public Guid TopicId { get; set; }
    public string Text { get; set; } = string.Empty;
    public int DifficultyLevel { get; set; } // 1=Easy, 2=Medium, 3=Hard

    public Topic Topic { get; set; } = null!;
    public ICollection<Option> Options { get; set; } = new List<Option>();
}
