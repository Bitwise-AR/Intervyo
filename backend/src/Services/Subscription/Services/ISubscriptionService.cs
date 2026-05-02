using SubscriptionService.DTOs;

namespace SubscriptionService.Services;

public interface ISubscriptionService
{
    Task<List<PlanDto>> GetPlansAsync();
    Task<SubscriptionDto> SubscribeAsync(SubscribeRequest request);
    Task<string> CreateCheckoutSessionAsync(SubscribeRequest request);
    Task HandleWebhookAsync(string json, string signature);
    Task<SubscriptionDto?> GetActiveSubscriptionAsync(Guid userId);
    Task<List<SubscriptionDto>> GetSubscriptionHistoryAsync(Guid userId);
    Task<PaymentDto> ConfirmPaymentAsync(Guid paymentId);
    Task<AdminPaymentSummaryDto> GetAdminPaymentSummaryAsync();
    Task CancelSubscriptionAsync(CancelSubscriptionRequest request);
}
