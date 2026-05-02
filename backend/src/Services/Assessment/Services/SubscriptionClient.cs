using System.Net;

namespace AssessmentService.Services;

public class SubscriptionClient : ISubscriptionClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<SubscriptionClient> _logger;

    public SubscriptionClient(HttpClient httpClient, ILogger<SubscriptionClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<bool> HasActiveSubscriptionAsync(Guid userId)
    {
        try
        {
            var response = await _httpClient.GetAsync($"api/subscriptions/my/{userId}");
            if (response.IsSuccessStatusCode)
                return true;

            if (response.StatusCode == HttpStatusCode.NotFound)
                return false;

            _logger.LogWarning("Unexpected response from subscription service: {StatusCode}", response.StatusCode);
            return false;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Unable to reach subscription service while checking active subscription for user {UserId}", userId);
            return false;
        }
    }
}
