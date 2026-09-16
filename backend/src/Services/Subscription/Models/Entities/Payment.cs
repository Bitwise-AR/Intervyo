namespace SubscriptionService.Models.Entities;

public class Payment
{
    public Guid Id { get; set; }
    public Guid SubscriptionId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string Status { get; set; } = "Pending"; 
    public string? RazorpayPaymentId { get; set; }

    public Subscription Subscription { get; set; } = null!;
}
