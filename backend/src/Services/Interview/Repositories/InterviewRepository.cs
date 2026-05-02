using InterviewService.Data;
using InterviewService.DTOs;
using InterviewService.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InterviewService.Repositories;

public class InterviewRepository : IInterviewRepository
{
    private readonly InterviewDbContext _context;

    public InterviewRepository(InterviewDbContext context)
    {
        _context = context;
    }

    public async Task<SessionDto> CreateSessionAsync(CreateSessionRequest request)
    {
        var session = new InterviewSession
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            TopicName = request.TopicName,
            Status = "Scheduled",
            ScheduledAt = request.ScheduledAt,
            Questions = request.Questions.Select(q => new InterviewQuestion
            {
                Id = Guid.NewGuid(),
                QuestionText = q.QuestionText,
                OrderIndex = q.OrderIndex
            }).ToList()
        };

        _context.InterviewSessions.Add(session);
        await _context.SaveChangesAsync();

        return MapToDto(session);
    }

    public async Task<SessionDto?> GetSessionByIdAsync(Guid sessionId)
    {
        var session = await _context.InterviewSessions
            .Include(s => s.Questions.OrderBy(q => q.OrderIndex))
            .Include(s => s.Responses)
            .Include(s => s.Feedback)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        return session == null ? null : MapToDto(session);
    }

    public async Task<List<SessionDto>> GetSessionsByUserAsync(Guid userId)
    {
        return await _context.InterviewSessions
            .Where(s => s.UserId == userId)
            .Include(s => s.Questions)
            .Include(s => s.Feedback)
            .OrderByDescending(s => s.ScheduledAt)
            .Select(s => MapToDto(s))
            .ToListAsync();
    }

    public async Task<InterviewResponseDto> SubmitResponseAsync(Guid sessionId, SubmitResponseRequest request)
    {
        var session = await _context.InterviewSessions.FindAsync(sessionId)
            ?? throw new KeyNotFoundException("Session not found.");

        if (session.Status == "Completed")
            throw new InvalidOperationException("Cannot submit response to a completed session.");

        session.Status = "InProgress";

        var response = new InterviewResponse
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            QuestionId = request.QuestionId,
            ResponseText = request.ResponseText,
            SubmittedAt = DateTime.UtcNow
        };

        _context.InterviewResponses.Add(response);
        await _context.SaveChangesAsync();

        return new InterviewResponseDto
        {
            Id = response.Id,
            QuestionId = response.QuestionId,
            ResponseText = response.ResponseText,
            SubmittedAt = response.SubmittedAt
        };
    }

    public async Task<InterviewFeedbackDto> AddFeedbackAsync(Guid sessionId, AddFeedbackRequest request)
    {
        var session = await _context.InterviewSessions
            .Include(s => s.Feedback)
            .FirstOrDefaultAsync(s => s.Id == sessionId)
            ?? throw new KeyNotFoundException("Session not found.");

        if (session.Feedback != null)
            throw new InvalidOperationException("Feedback already exists for this session.");

        session.Status = "Completed";
        session.CompletedAt = DateTime.UtcNow;

        var feedback = new InterviewFeedback
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            OverallRating = request.OverallRating,
            Comments = request.Comments,
            CreatedAt = DateTime.UtcNow
        };

        _context.InterviewFeedbacks.Add(feedback);
        await _context.SaveChangesAsync();

        return new InterviewFeedbackDto
        {
            Id = feedback.Id,
            OverallRating = feedback.OverallRating,
            Comments = feedback.Comments,
            CreatedAt = feedback.CreatedAt
        };
    }

    private static SessionDto MapToDto(InterviewSession s) => new()
    {
        Id = s.Id,
        UserId = s.UserId,
        TopicName = s.TopicName,
        Status = s.Status,
        ScheduledAt = s.ScheduledAt,
        CompletedAt = s.CompletedAt,
        Questions = s.Questions.Select(q => new InterviewQuestionDto
        {
            Id = q.Id,
            QuestionText = q.QuestionText,
            OrderIndex = q.OrderIndex
        }).ToList(),
        Responses = s.Responses.Select(r => new InterviewResponseDto
        {
            Id = r.Id,
            QuestionId = r.QuestionId,
            ResponseText = r.ResponseText,
            SubmittedAt = r.SubmittedAt
        }).ToList(),
        Feedback = s.Feedback == null ? null : new InterviewFeedbackDto
        {
            Id = s.Feedback.Id,
            OverallRating = s.Feedback.OverallRating,
            Comments = s.Feedback.Comments,
            CreatedAt = s.Feedback.CreatedAt
        }
    };
}
