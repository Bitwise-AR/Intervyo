namespace AssessmentService.Services;

public interface IIdentityClient
{
    Task DeductCreditsAsync(Guid userId, int amount);
}
