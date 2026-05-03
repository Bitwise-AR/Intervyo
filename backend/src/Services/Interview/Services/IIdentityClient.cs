namespace InterviewService.Services;

public interface IIdentityClient
{
    Task DeductCreditsAsync(Guid userId, int amount);
}
