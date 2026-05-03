namespace AssessmentService.DTOs;

public class TopicDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public int QuestionCount { get; set; }
}

public class CreateTopicRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class UpdateTopicRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class TopicStatsDto
{
    public Guid TopicId { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public int TotalQuestions { get; set; }
    public int TotalAttempts { get; set; }
    public int CompletedAttempts { get; set; }
    public double AveragePercentage { get; set; }
    public DateTime? LastAttemptAt { get; set; }
}

public class QuestionDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public int DifficultyLevel { get; set; }
    public List<OptionDto> Options { get; set; } = new();
}

public class OptionDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}

public class CreateQuestionRequest
{
    public Guid TopicId { get; set; }
    public string Text { get; set; } = string.Empty;
    public int DifficultyLevel { get; set; }
    public List<CreateOptionRequest> Options { get; set; } = new();
}

public class CreateOptionRequest
{
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}

public class UpdateQuestionRequest
{
    public string Text { get; set; } = string.Empty;
    public int DifficultyLevel { get; set; }
    public List<CreateOptionRequest> Options { get; set; } = new();
}

public class StartAttemptRequest
{
    public Guid TopicId { get; set; }
    public Guid UserId { get; set; }
}

public class SubmitAnswerDto
{
    public Guid QuestionId { get; set; }
    public Guid SelectedOptionId { get; set; }
}

public class SubmitAttemptRequest
{
    public List<SubmitAnswerDto> Answers { get; set; } = new();
    public string UserEmail { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public int ProctorWarnings { get; set; }
    public bool AutoSubmittedByProctor { get; set; }
    public string ProctorNotes { get; set; } = string.Empty;
}

public class AttemptResultDto
{
    public Guid AttemptId { get; set; }
    public Guid UserId { get; set; }
    public Guid TopicId { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public int Score { get; set; }
    public int TotalQuestions { get; set; }
    public double Percentage { get; set; }
    public int ProctorWarnings { get; set; }
    public bool AutoSubmittedByProctor { get; set; }
    public string ProctorNotes { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class CustomAssessmentRequest
{
    public string TargetRole { get; set; } = string.Empty;
    public string Skills { get; set; } = string.Empty;
    public int NumberOfQuestions { get; set; } = 5;
    public Guid UserId { get; set; }
}

public class CustomAssessmentResponse
{
    public Guid AttemptId { get; set; }
    public List<QuestionDto> Questions { get; set; } = new();
}
