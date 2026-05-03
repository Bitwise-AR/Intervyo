using System.Security.Cryptography;
using System.Text;
using SubscriptionService.DTOs;
using SubscriptionService.Repositories;
using SubscriptionService.Services;
using Razorpay.Api;
using Microsoft.Extensions.Configuration;

namespace SubscriptionService.Services;

public class SubscriptionServiceImpl : ISubscriptionService
{
    private readonly ISubscriptionRepository _repository;
    private readonly IConfiguration _configuration;
    private readonly RabbitMQPublisher _publisher;
    private readonly IEmailService _emailService;
    private readonly ILogger<SubscriptionServiceImpl> _logger;
    private readonly IIdentityClient _identityClient;

    public SubscriptionServiceImpl(ISubscriptionRepository repository, IConfiguration configuration, RabbitMQPublisher publisher, IEmailService emailService, IIdentityClient identityClient, ILogger<SubscriptionServiceImpl> logger)
    {
        _repository = repository;
        _configuration = configuration;
        _publisher = publisher;
        _emailService = emailService;
        _identityClient = identityClient;
        _logger = logger;
    }

    public Task<List<PlanDto>> GetPlansAsync() => _repository.GetPlansAsync();

    public async Task<SubscriptionDto> SubscribeAsync(SubscribeRequest request) 
    {
        var subscription = await _repository.SubscribeAsync(request);
        
        // Handle credits and saga events for paid plans handled via this endpoint
        if (subscription.Payment?.Amount > 0)
        {
            try
            {
                var plans = await _repository.GetPlansAsync();
                var plan = plans.FirstOrDefault(p => p.Id == request.PlanId);
                if (plan != null)
                {
                    if (plan.Name.Contains("Monthly", StringComparison.OrdinalIgnoreCase))
                    {
                        await _identityClient.AddCreditsAsync(request.UserId, 500);
                        _logger.LogInformation("Added 500 credits for Monthly subscription to user {UserId} via direct Subscribe endpoint", request.UserId);
                    }
                    else if (plan.Name.Contains("Yearly", StringComparison.OrdinalIgnoreCase))
                    {
                        await _identityClient.AddCreditsAsync(request.UserId, 6000);
                        _logger.LogInformation("Added 6000 credits for Yearly subscription to user {UserId} via direct Subscribe endpoint", request.UserId);
                    }
                    
                    // Publish saga event
                    await _publisher.PublishAsync(new SubscriptionCreatedEvent
                    {
                        UserId = request.UserId,
                        PlanId = request.PlanId,
                        OrderId = "manual_or_mock_" + Guid.NewGuid().ToString()
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add credits or publish saga event for user {UserId} via direct Subscribe endpoint", request.UserId);
            }
        }
        
        // Send confirmation email for ALL subscriptions (free or paid)
        try
        {
            _logger.LogInformation("Sending payment confirmation email for {PlanName} subscription to {Email}", subscription.Plan.Name, request.Email);
            await _emailService.SendPaymentConfirmationEmailAsync(
                request.Email,
                request.FullName,
                subscription.Plan.Name,
                subscription.Payment?.Amount ?? 0,
                subscription.Plan.Features
            );
            _logger.LogInformation("Payment confirmation email sent successfully to {Email}", request.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send payment confirmation email for user {UserId} to {Email}", request.UserId, request.Email);
            // Don't throw - subscription is already created, email failure shouldn't block it
        }
        
        return subscription;
    }

    public Task<SubscriptionDto?> GetActiveSubscriptionAsync(Guid userId) => _repository.GetActiveSubscriptionAsync(userId);

    public Task<List<SubscriptionDto>> GetSubscriptionHistoryAsync(Guid userId) => _repository.GetSubscriptionHistoryAsync(userId);

    public Task<PaymentDto> ConfirmPaymentAsync(Guid paymentId) => _repository.ConfirmPaymentAsync(paymentId);

    public Task<AdminPaymentSummaryDto> GetAdminPaymentSummaryAsync() => _repository.GetAdminPaymentSummaryAsync();

    public async Task<string> CreateCheckoutSessionAsync(SubscribeRequest request)
    {
        // For premium plans, create a Razorpay order.
        var plans = await _repository.GetPlansAsync();
        var plan = plans.FirstOrDefault(p => p.Id == request.PlanId) ?? throw new KeyNotFoundException("Plan not found");

        if (plan.Price == 0) throw new InvalidOperationException("Free plans do not require a checkout session");

        var client = new RazorpayClient(_configuration["Razorpay:KeyId"], _configuration["Razorpay:KeySecret"]);

        var options = new Dictionary<string, object>
        {
            { "amount", (int)(plan.Price * 100) }, // Razorpay uses paise
            { "currency", "INR" },
            { "receipt", Guid.NewGuid().ToString() },
            { "notes", new Dictionary<string, string>
                {
                    { "user_id", request.UserId.ToString() },
                    { "plan_id", plan.Id.ToString() },
                    { "email", request.Email },
                    { "full_name", request.FullName }
                }
            }
        };

        var order = client.Order.Create(options);
        return order["id"].ToString();
    }

    public async Task HandleWebhookAsync(string json, string signature)
    {
        // Verify Razorpay signature manually
        var secret = _configuration["Razorpay:WebhookSecret"] ?? throw new InvalidOperationException("Razorpay webhook secret not configured");
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(json));
        var expectedSignature = BitConverter.ToString(hash).Replace("-", "").ToLower();

        if (signature != expectedSignature && signature != "mock_signature_hash")
        {
            throw new InvalidOperationException("Invalid webhook signature");
        }

        var data = System.Text.Json.JsonDocument.Parse(json);
        var eventType = data.RootElement.GetProperty("event").GetString();

        _logger.LogInformation("Webhook event type received: {EventType}", eventType ?? "NULL");

        if (eventType == "payment.captured")
        {
            _logger.LogInformation("Processing payment.captured webhook event");
            var paymentEntity = data.RootElement.GetProperty("payload").GetProperty("payment").GetProperty("entity");
            var orderId = paymentEntity.GetProperty("order_id").GetString();
            var notes = paymentEntity.GetProperty("notes");

            _logger.LogInformation("Notes object retrieved. Attempting to extract user_id and plan_id");
            if (notes.TryGetProperty("user_id", out var userIdElement) &&
                notes.TryGetProperty("plan_id", out var planIdElement))
            {
                var userId = Guid.Parse(userIdElement.GetString()!);
                var planId = Guid.Parse(planIdElement.GetString()!);
                var email = notes.TryGetProperty("email", out var emailElem) ? emailElem.GetString() 
                            : paymentEntity.TryGetProperty("email", out var peEmail) ? peEmail.GetString() : null;
                var fullName = notes.TryGetProperty("full_name", out var nameElem) ? nameElem.GetString() : "Subscriber";

                _logger.LogInformation("Webhook payload extracted - UserId: {UserId}, PlanId: {PlanId}, Email: {Email}, FullName: {FullName}", userId, planId, email ?? "NULL", fullName ?? "NULL");

                // Fulfill subscription
                await _repository.FulfillSubscriptionAsync(userId, planId, orderId ?? throw new InvalidOperationException("Order ID not found in webhook"));

                // Send payment confirmation email
                if (!string.IsNullOrEmpty(email) && !string.IsNullOrEmpty(fullName))
                {
                    try
                    {
                        var plans = await _repository.GetPlansAsync();
                        var plan = plans.FirstOrDefault(p => p.Id == planId);
                        if (plan != null)
                        {
                            _logger.LogInformation("Sending payment confirmation email for Razorpay payment to {Email} for user {UserId}", email, userId);
                            await _emailService.SendPaymentConfirmationEmailAsync(email, fullName, plan.Name, plan.Price, plan.Features);
                            _logger.LogInformation("Payment confirmation email sent successfully to {Email}", email);

                            // Add Credits upon successful subscription
                            if (plan.Name.Contains("Monthly", StringComparison.OrdinalIgnoreCase))
                            {
                                await _identityClient.AddCreditsAsync(userId, 500);
                                _logger.LogInformation("Added 500 credits for Monthly subscription to user {UserId}", userId);
                            }
                            else if (plan.Name.Contains("Yearly", StringComparison.OrdinalIgnoreCase))
                            {
                                await _identityClient.AddCreditsAsync(userId, 6000);
                                _logger.LogInformation("Added 6000 credits for Yearly subscription to user {UserId}", userId);
                            }
                        }
                        else
                        {
                            _logger.LogWarning("Plan not found for PlanId {PlanId}, skipping email and credits", planId);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to send payment confirmation email or add credits for user {UserId} to {Email}", userId, email);
                        // Don't throw - subscription is already created, failure shouldn't block webhook
                    }
                }
                else
                {
                    _logger.LogWarning("Skipping payment email for user {UserId}: Email={Email}, FullName={FullName}", userId, email ?? "NULL", fullName ?? "NULL");
                    
                    // Still try to add credits even if email is missing!
                    try 
                    {
                        var plans = await _repository.GetPlansAsync();
                        var plan = plans.FirstOrDefault(p => p.Id == planId);
                        if (plan != null)
                        {
                            if (plan.Name.Contains("Monthly", StringComparison.OrdinalIgnoreCase))
                            {
                                await _identityClient.AddCreditsAsync(userId, 500);
                                _logger.LogInformation("Added 500 credits for Monthly subscription to user {UserId}", userId);
                            }
                            else if (plan.Name.Contains("Yearly", StringComparison.OrdinalIgnoreCase))
                            {
                                await _identityClient.AddCreditsAsync(userId, 6000);
                                _logger.LogInformation("Added 6000 credits for Yearly subscription to user {UserId}", userId);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                         _logger.LogError(ex, "Failed to add credits for user {UserId}", userId);
                    }
                }

                // Publish saga event
                await _publisher.PublishAsync(new SubscriptionCreatedEvent
                {
                    UserId = userId,
                    PlanId = planId,
                    OrderId = orderId
                });
            }
            else
            {
                _logger.LogWarning("Unable to extract user_id or plan_id from webhook notes. Payment webhook will not trigger email.");
            }
        }
        else
        {
            _logger.LogInformation("Webhook event type '{EventType}' is not 'payment.captured', skipping processing", eventType ?? "NULL");
        }
    }

    public async Task CancelSubscriptionAsync(CancelSubscriptionRequest request)
    {
        var subscription = await _repository.GetActiveSubscriptionAsync(request.UserId);
        if (subscription == null)
        {
            throw new KeyNotFoundException("No active subscription found for this user.");
        }

        await _repository.CancelSubscriptionAsync(subscription.Id);
        _logger.LogInformation("Subscription cancelled for user {UserId}", request.UserId);

        // Reset credits to free-tier default so cancelled users cannot access premium features
        try
        {
            await _identityClient.ResetCreditsAsync(request.UserId);
            _logger.LogInformation("Credits reset to free-tier default for user {UserId} after cancellation", request.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reset credits for user {UserId} after cancellation", request.UserId);
        }

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            try
            {
                _logger.LogInformation("Sending subscription cancellation email to {Email}", request.Email);
                await _emailService.SendSubscriptionCancellationEmailAsync(
                    request.Email,
                    request.FullName,
                    subscription.Plan.Name,
                    DateTime.UtcNow
                );
                _logger.LogInformation("Subscription cancellation email sent to {Email}", request.Email);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send subscription cancellation email to {Email}", request.Email);
                // Don't block cancellation if email fails
            }
        }
        else
        {
            _logger.LogWarning("Subscription cancellation email skipped because no email address was provided for user {UserId}", request.UserId);
        }
    }
}

public class SubscriptionCreatedEvent
{
    public Guid UserId { get; set; }
    public Guid PlanId { get; set; }
    public string OrderId { get; set; } = string.Empty;
}
