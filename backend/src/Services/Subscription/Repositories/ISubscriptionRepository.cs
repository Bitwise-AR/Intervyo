using SubscriptionService.DTOs;

namespace SubscriptionService.Repositories;

public interface ISubscriptionRepository
{
    Task<List<PlanDto>> GetPlansAsync();
    Task<SubscriptionDto> SubscribeAsync(SubscribeRequest request);
    Task<SubscriptionDto?> GetActiveSubscriptionAsync(Guid userId);
    Task<List<SubscriptionDto>> GetSubscriptionHistoryAsync(Guid userId);
    Task<PaymentDto> ConfirmPaymentAsync(Guid paymentId);
    Task<AdminPaymentSummaryDto> GetAdminPaymentSummaryAsync();
    Task FulfillSubscriptionAsync(Guid userId, Guid planId, string razorpayOrderId);
    Task CancelSubscriptionAsync(Guid subscriptionId);
}
