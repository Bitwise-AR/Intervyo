namespace SubscriptionService.Services;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
    Task SendPaymentConfirmationEmailAsync(string to, string userName, string planName, decimal amount, string features);
    Task SendSubscriptionCancellationEmailAsync(string to, string? userName, string planName, DateTime cancelledAt);
}
