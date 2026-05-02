namespace SubscriptionService.DTOs;

public class PlanDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationDays { get; set; }
    public string Features { get; set; } = "[]";
}

public class SubscribeRequest
{
    public Guid UserId { get; set; }
    public Guid PlanId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
}

public class SubscriptionDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public PlanDto Plan { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CancelledAt { get; set; }
    public PaymentDto? Payment { get; set; }
}

public class PaymentDto
{
    public Guid Id { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class AdminPaymentDto
{
    public Guid PaymentId { get; set; }
    public Guid SubscriptionId { get; set; }
    public Guid UserId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsActiveSubscription { get; set; }
}

public class AdminPaymentSummaryDto
{
    public List<AdminPaymentDto> Payments { get; set; } = new();
    public decimal TotalAmountGenerated { get; set; }
    public int PremiumUsersCount { get; set; }
}

public class CancelSubscriptionRequest
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }
}
