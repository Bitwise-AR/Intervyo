using System.Net.Http.Json;

namespace AssessmentService.Services;

public class IdentityClient : IIdentityClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<IdentityClient> _logger;

    public IdentityClient(HttpClient httpClient, ILogger<IdentityClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task DeductCreditsAsync(Guid userId, int amount)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"api/auth/{userId}/deduct-credits");
            request.Content = JsonContent.Create(amount);
            
            var response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to deduct credits in Identity Service: {StatusCode} {Content}", response.StatusCode, content);
                
                if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    // Likely insufficient credits
                    throw new InvalidOperationException("You do not have enough credits to start this assessment. Please upgrade to a Premium plan or purchase more credits.");
                }
                throw new InvalidOperationException("Failed to process credits at this time. Please try again.");
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Unable to reach Identity service while deducting credits for user {UserId}", userId);
            throw new InvalidOperationException("Failed to reach billing service. Please try again later.");
        }
    }
}
