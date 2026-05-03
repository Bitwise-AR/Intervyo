namespace SubscriptionService.Services;

public interface IIdentityClient
{
    Task AddCreditsAsync(Guid userId, int amount);
    Task ResetCreditsAsync(Guid userId);
}
