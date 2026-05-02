namespace SubscriptionService.Models.Entities;

public class Subscription
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid PlanId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? RazorpayOrderId { get; set; }

    public Plan Plan { get; set; } = null!;
    public Payment? Payment { get; set; }
}
