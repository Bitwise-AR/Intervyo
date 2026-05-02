using AssessmentService.Data;
using AssessmentService.DTOs;
using AssessmentService.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssessmentService.Repositories;

public class AssessmentRepository : IAssessmentRepository
{
    private readonly AssessmentDbContext _context;

    public AssessmentRepository(AssessmentDbContext context)
    {
        _context = context;
    }

    public async Task<List<TopicDto>> GetTopicsAsync(bool includeInactive = false)
    {
        return await _context.Topics
            .Where(t => includeInactive || t.IsActive)
            .Select(t => new TopicDto
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                IsActive = t.IsActive,
                CreatedAt = t.CreatedAt,
                QuestionCount = t.Questions.Count
            })
            .ToListAsync();
    }

    public async Task<TopicDto?> GetTopicByIdAsync(Guid id)
    {
        return await _context.Topics
            .Where(t => t.Id == id)
            .Select(t => new TopicDto
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                IsActive = t.IsActive,
                CreatedAt = t.CreatedAt,
                QuestionCount = t.Questions.Count
            })
            .FirstOrDefaultAsync();
    }

    public async Task<TopicDto> CreateTopicAsync(CreateTopicRequest request)
    {
        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description
        };
        _context.Topics.Add(topic);
        await _context.SaveChangesAsync();

        return new TopicDto
        {
            Id = topic.Id,
            Name = topic.Name,
            Description = topic.Description,
            IsActive = topic.IsActive,
            CreatedAt = topic.CreatedAt,
            QuestionCount = 0
        };
    }

    public async Task<TopicDto> UpdateTopicAsync(Guid id, UpdateTopicRequest request)
    {
        var topic = await _context.Topics.Include(t => t.Questions).FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new KeyNotFoundException("Topic not found.");

        topic.Name = request.Name.Trim();
        topic.Description = request.Description.Trim();
        await _context.SaveChangesAsync();

        return new TopicDto
        {
            Id = topic.Id,
            Name = topic.Name,
            Description = topic.Description,
            IsActive = topic.IsActive,
            CreatedAt = topic.CreatedAt,
            QuestionCount = topic.Questions.Count
        };
    }

    public async Task<TopicDto> SetTopicActiveAsync(Guid id, bool isActive)
    {
        var topic = await _context.Topics.Include(t => t.Questions).FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new KeyNotFoundException("Topic not found.");

        topic.IsActive = isActive;
        await _context.SaveChangesAsync();

        return new TopicDto
        {
            Id = topic.Id,
            Name = topic.Name,
            Description = topic.Description,
            IsActive = topic.IsActive,
            CreatedAt = topic.CreatedAt,
            QuestionCount = topic.Questions.Count
        };
    }

    public async Task DeleteTopicAsync(Guid id)
    {
        var topic = await _context.Topics.FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new KeyNotFoundException("Topic not found.");

        _context.Topics.Remove(topic);
        await _context.SaveChangesAsync();
    }

    public async Task<TopicStatsDto> GetTopicStatsAsync(Guid id)
    {
        var topic = await _context.Topics
            .Include(t => t.Questions)
            .Include(t => t.QuizAttempts)
            .FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new KeyNotFoundException("Topic not found.");

        var completedAttempts = topic.QuizAttempts.Where(a => a.CompletedAt != null).ToList();

        return new TopicStatsDto
        {
            TopicId = topic.Id,
            TopicName = topic.Name,
            TotalQuestions = topic.Questions.Count,
            TotalAttempts = topic.QuizAttempts.Count,
            CompletedAttempts = completedAttempts.Count,
            AveragePercentage = completedAttempts.Count == 0
                ? 0
                : Math.Round(completedAttempts.Average(a => a.TotalQuestions > 0 ? (double)a.Score / a.TotalQuestions * 100 : 0), 2),
            LastAttemptAt = topic.QuizAttempts.OrderByDescending(a => a.StartedAt).Select(a => (DateTime?)a.StartedAt).FirstOrDefault()
        };
    }

    public async Task<List<QuestionDto>> GetQuestionsByTopicAsync(Guid topicId)
    {
        return await _context.Questions
            .Where(q => q.TopicId == topicId)
            .Select(q => new QuestionDto
            {
                Id = q.Id,
                Text = q.Text,
                DifficultyLevel = q.DifficultyLevel,
                Options = q.Options.Select(o => new OptionDto
                {
                    Id = o.Id,
                    Text = o.Text,
                    IsCorrect = o.IsCorrect
                }).ToList()
            })
            .ToListAsync();
    }

    public async Task<QuestionDto> CreateQuestionAsync(CreateQuestionRequest request)
    {
        var question = new Question
        {
            Id = Guid.NewGuid(),
            TopicId = request.TopicId,
            Text = request.Text,
            DifficultyLevel = request.DifficultyLevel,
            Options = request.Options.Select(o => new Option
            {
                Id = Guid.NewGuid(),
                Text = o.Text,
                IsCorrect = o.IsCorrect
            }).ToList()
        };

        _context.Questions.Add(question);
        await _context.SaveChangesAsync();

        return new QuestionDto
        {
            Id = question.Id,
            Text = question.Text,
            DifficultyLevel = question.DifficultyLevel,
            Options = question.Options.Select(o => new OptionDto
            {
                Id = o.Id,
                Text = o.Text,
                IsCorrect = o.IsCorrect
            }).ToList()
        };
    }

    public async Task<QuestionDto> UpdateQuestionAsync(Guid id, UpdateQuestionRequest request)
    {
        var question = await _context.Questions
            .Include(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == id)
            ?? throw new KeyNotFoundException("Question not found.");

        question.Text = request.Text.Trim();
        question.DifficultyLevel = request.DifficultyLevel;

        var existingOptions = question.Options.ToList();
        question.Options.Clear();
        _context.Options.RemoveRange(existingOptions);

        var updatedOptions = request.Options.Select(o => new Option
        {
            Id = Guid.NewGuid(),
            QuestionId = question.Id,
            Text = o.Text.Trim(),
            IsCorrect = o.IsCorrect
        }).ToList();

        _context.Options.AddRange(updatedOptions);

        await _context.SaveChangesAsync();

        return new QuestionDto
        {
            Id = question.Id,
            Text = question.Text,
            DifficultyLevel = question.DifficultyLevel,
            Options = updatedOptions.Select(o => new OptionDto
            {
                Id = o.Id,
                Text = o.Text,
                IsCorrect = o.IsCorrect
            }).ToList()
        };
    }

    public async Task DeleteQuestionAsync(Guid id)
    {
        var question = await _context.Questions.FirstOrDefaultAsync(q => q.Id == id)
            ?? throw new KeyNotFoundException("Question not found.");

        _context.Questions.Remove(question);
        await _context.SaveChangesAsync();
    }

    public async Task<int> GetAttemptCountByUserAsync(Guid userId)
    {
        return await _context.QuizAttempts.CountAsync(a => a.UserId == userId);
    }

    public async Task<Guid> StartAttemptAsync(StartAttemptRequest request, int totalQuestions)
    {
        var attempt = new QuizAttempt
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            TopicId = request.TopicId,
            TotalQuestions = totalQuestions,
            StartedAt = DateTime.UtcNow
        };

        _context.QuizAttempts.Add(attempt);
        await _context.SaveChangesAsync();
        return attempt.Id;
    }

    public async Task<AttemptResultDto> SubmitAttemptAsync(Guid attemptId, SubmitAttemptRequest request)
    {
        var attempt = await _context.QuizAttempts
            .Include(a => a.Topic)
            .FirstOrDefaultAsync(a => a.Id == attemptId)
            ?? throw new KeyNotFoundException("Attempt not found.");

        int score = 0;

        foreach (var answer in request.Answers)
        {
            var option = await _context.Options.FindAsync(answer.SelectedOptionId);
            var isCorrect = option?.IsCorrect ?? false;

            if (isCorrect) score++;

            _context.AttemptAnswers.Add(new AttemptAnswer
            {
                Id = Guid.NewGuid(),
                AttemptId = attemptId,
                QuestionId = answer.QuestionId,
                SelectedOptionId = answer.SelectedOptionId,
                IsCorrect = isCorrect
            });
        }

        attempt.Score = score;
        attempt.ProctorWarnings = Math.Max(0, request.ProctorWarnings);
        attempt.AutoSubmittedByProctor = request.AutoSubmittedByProctor;
        attempt.ProctorNotes = (request.ProctorNotes ?? string.Empty).Trim();
        attempt.CompletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return new AttemptResultDto
        {
            AttemptId = attempt.Id,
            UserId = attempt.UserId,
            TopicId = attempt.TopicId,
            TopicName = attempt.Topic.Name,
            Score = score,
            TotalQuestions = attempt.TotalQuestions,
            Percentage = attempt.TotalQuestions > 0 ? Math.Round((double)score / attempt.TotalQuestions * 100, 2) : 0,
            ProctorWarnings = attempt.ProctorWarnings,
            AutoSubmittedByProctor = attempt.AutoSubmittedByProctor,
            ProctorNotes = attempt.ProctorNotes,
            StartedAt = attempt.StartedAt,
            CompletedAt = attempt.CompletedAt
        };
    }

    public async Task<AttemptResultDto?> GetAttemptResultAsync(Guid attemptId)
    {
        return await _context.QuizAttempts
            .Where(a => a.Id == attemptId)
            .Select(a => new AttemptResultDto
            {
                AttemptId = a.Id,
                UserId = a.UserId,
                TopicId = a.TopicId,
                TopicName = a.Topic.Name,
                Score = a.Score,
                TotalQuestions = a.TotalQuestions,
                Percentage = a.TotalQuestions > 0 ? Math.Round((double)a.Score / a.TotalQuestions * 100, 2) : 0,
                ProctorWarnings = a.ProctorWarnings,
                AutoSubmittedByProctor = a.AutoSubmittedByProctor,
                ProctorNotes = a.ProctorNotes,
                StartedAt = a.StartedAt,
                CompletedAt = a.CompletedAt
            })
            .FirstOrDefaultAsync();
    }

    public async Task<List<AttemptResultDto>> GetAttemptResultsByUserAsync(Guid userId)
    {
        return await _context.QuizAttempts
            .Where(a => a.UserId == userId && a.CompletedAt != null)
            .OrderByDescending(a => a.CompletedAt)
            .Select(a => new AttemptResultDto
            {
                AttemptId = a.Id,
                UserId = a.UserId,
                TopicId = a.TopicId,
                TopicName = a.Topic.Name,
                Score = a.Score,
                TotalQuestions = a.TotalQuestions,
                Percentage = a.TotalQuestions > 0 ? Math.Round((double)a.Score / a.TotalQuestions * 100, 2) : 0,
                ProctorWarnings = a.ProctorWarnings,
                AutoSubmittedByProctor = a.AutoSubmittedByProctor,
                ProctorNotes = a.ProctorNotes,
                StartedAt = a.StartedAt,
                CompletedAt = a.CompletedAt
            })
            .ToListAsync();
    }
}
