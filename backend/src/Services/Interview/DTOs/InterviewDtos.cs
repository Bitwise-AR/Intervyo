namespace InterviewService.DTOs;

public class CreateSessionRequest
{
    public Guid UserId { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public DateTime ScheduledAt { get; set; }
    public List<CreateInterviewQuestionRequest> Questions { get; set; } = new();
}

public class CreateCustomSessionRequest
{
    public string TargetRole { get; set; } = string.Empty;
    public Microsoft.AspNetCore.Http.IFormFile? Resume { get; set; }
}

public class CreateInterviewQuestionRequest
{
    public string QuestionText { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
}

public class SessionDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime ScheduledAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<InterviewQuestionDto> Questions { get; set; } = new();
    public List<InterviewResponseDto> Responses { get; set; } = new();
    public InterviewFeedbackDto? Feedback { get; set; }
}

public class InterviewQuestionDto
{
    public Guid Id { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
}

public class SubmitResponseRequest
{
    public Guid QuestionId { get; set; }
    public string ResponseText { get; set; } = string.Empty;
}

public class InterviewResponseDto
{
    public Guid Id { get; set; }
    public Guid QuestionId { get; set; }
    public string ResponseText { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
}

public class AddFeedbackRequest
{
    public int OverallRating { get; set; }
    public string Comments { get; set; } = string.Empty;
}

public class InterviewFeedbackDto
{
    public Guid Id { get; set; }
    public int OverallRating { get; set; }
    public string Comments { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
