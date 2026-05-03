using System.Net.Http.Json;

namespace SubscriptionService.Services;

public class IdentityClient : IIdentityClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<IdentityClient> _logger;

    public IdentityClient(HttpClient httpClient, ILogger<IdentityClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task AddCreditsAsync(Guid userId, int amount)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"api/auth/{userId}/add-credits");
            request.Content = JsonContent.Create(amount);
            
            var response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to add credits in Identity Service: {StatusCode} {Content}", response.StatusCode, content);
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Unable to reach Identity service while adding credits for user {UserId}", userId);
        }
    }

    public async Task ResetCreditsAsync(Guid userId)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"api/auth/{userId}/reset-credits");
            var response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to reset credits in Identity Service: {StatusCode} {Content}", response.StatusCode, content);
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Unable to reach Identity service while resetting credits for user {UserId}", userId);
        }
    }
}
