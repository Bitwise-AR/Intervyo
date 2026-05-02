namespace AssessmentService.Services;

public interface ISubscriptionClient
{
    Task<bool> HasActiveSubscriptionAsync(Guid userId);
}
