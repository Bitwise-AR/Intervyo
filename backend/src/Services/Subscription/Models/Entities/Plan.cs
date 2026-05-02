namespace SubscriptionService.Models.Entities;

public class Plan
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationDays { get; set; }
    public string Features { get; set; } = "[]"; // JSON array
    public string? StripePriceId { get; set; }

    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
}
