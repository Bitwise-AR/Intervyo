using InterviewService.Exceptions;
using System.Net.Http.Json;

namespace InterviewService.Services;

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
                
                if (response.StatusCode == System.Net.HttpStatusCode.Conflict || response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    throw new ConflictException("You do not have enough credits to schedule a mock interview. Please upgrade to a Premium plan or purchase more credits.");
                }
                throw new ServiceException("Failed to process credits at this time. Please try again.", response.StatusCode);
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Unable to reach Identity service while deducting credits for user {UserId}", userId);
            throw new InvalidOperationException("Failed to reach billing service. Please try again later.");
        }
    }
}
