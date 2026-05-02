using Microsoft.AspNetCore.Mvc;
using SubscriptionService.DTOs;
using SubscriptionService.Services;
using System.IO;

namespace SubscriptionService.Controllers;

[ApiController]
[Route("api/subscriptions")]
public class SubscriptionController : ControllerBase
{
    private readonly ISubscriptionService _service;
    private readonly ILogger<SubscriptionController> _logger;

    public SubscriptionController(ISubscriptionService service, ILogger<SubscriptionController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet("plans")]
    public async Task<ActionResult<List<PlanDto>>> GetPlans()
    {
        _logger.LogInformation("Fetching subscription plans");
        return Ok(await _service.GetPlansAsync());
    }

    [HttpPost("subscribe")]
    public async Task<ActionResult<SubscriptionDto>> Subscribe([FromBody] SubscribeRequest request)
    {
        _logger.LogInformation("Subscribing user {UserId} to plan {PlanId}", request.UserId, request.PlanId);
        // Used for free plans or mock dev flows
        var subscription = await _service.SubscribeAsync(request);
        _logger.LogInformation("Subscription created for user {UserId}, email notification sent to {Email}", request.UserId, request.Email);
        return Created(string.Empty, subscription);
    }

    [HttpPost("checkout")]
    public async Task<ActionResult> Checkout([FromBody] SubscribeRequest request)
    {
        _logger.LogInformation("Creating checkout session for user {UserId}", request.UserId);
        var sessionUrl = await _service.CreateCheckoutSessionAsync(request);
        return Ok(new { Url = sessionUrl });
    }

    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook()
    {
        var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
        var signature = Request.Headers["X-Razorpay-Signature"];

        try
        {
            _logger.LogInformation("Processing Razorpay webhook");
            await _service.HandleWebhookAsync(json, signature!);
            _logger.LogInformation("Razorpay webhook processed successfully; payment confirmation email was requested");
            return Ok();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Razorpay webhook processing failed");
            return BadRequest(e.Message);
        }
    }

    [HttpGet("my/{userId}")]
    public async Task<ActionResult<SubscriptionDto>> GetMySubscription(Guid userId)
    {
        _logger.LogInformation("Fetching subscription for user {UserId}", userId);
        var subscription = await _service.GetActiveSubscriptionAsync(userId);
        if (subscription == null)
        {
            _logger.LogWarning("No active subscription found for user {UserId}", userId);
            return NotFound("No active subscription found.");
        }
        return Ok(subscription);
    }

    [HttpGet("history/{userId}")]
    public async Task<ActionResult<List<SubscriptionDto>>> GetSubscriptionHistory(Guid userId)
    {
        _logger.LogInformation("Fetching subscription history for user {UserId}", userId);
        return Ok(await _service.GetSubscriptionHistoryAsync(userId));
    }

    [HttpGet("admin/payments")]
    public async Task<ActionResult<AdminPaymentSummaryDto>> GetAdminPaymentSummary()
    {
        _logger.LogInformation("Fetching admin payment summary");
        return Ok(await _service.GetAdminPaymentSummaryAsync());
    }

    [HttpPost("cancel")]
    public async Task<IActionResult> CancelSubscription([FromBody] CancelSubscriptionRequest request)
    {
        _logger.LogInformation("Cancelling subscription for user {UserId}", request.UserId);
        await _service.CancelSubscriptionAsync(request);
        _logger.LogInformation("Subscription cancelled successfully for user {UserId}", request.UserId);
        return Ok(new { message = "Subscription cancelled successfully" });
    }
}
