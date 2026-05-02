using Microsoft.EntityFrameworkCore;
using SubscriptionService.Data;
using SubscriptionService.DTOs;
using SubscriptionService.Models.Entities;

namespace SubscriptionService.Repositories;

public class SubscriptionRepository : ISubscriptionRepository
{
    private readonly SubscriptionDbContext _context;

    public SubscriptionRepository(SubscriptionDbContext context)
    {
        _context = context;
    }

    public async Task<List<PlanDto>> GetPlansAsync()
    {
        return await _context.Plans
            .Select(p => new PlanDto
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price,
                DurationDays = p.DurationDays,
                Features = p.Features
            })
            .ToListAsync();
    }

    public async Task<SubscriptionDto> SubscribeAsync(SubscribeRequest request)
    {
        var plan = await _context.Plans.FindAsync(request.PlanId)
            ?? throw new KeyNotFoundException("Plan not found.");

        // Deactivate existing active subscriptions
        var existing = await _context.Subscriptions
            .Where(s => s.UserId == request.UserId && s.IsActive)
            .ToListAsync();

        foreach (var sub in existing)
            sub.IsActive = false;

        var subscription = new Subscription
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            PlanId = request.PlanId,
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(plan.DurationDays),
            IsActive = true
        };

        _context.Subscriptions.Add(subscription);

        // Create mock payment
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            SubscriptionId = subscription.Id,
            Amount = plan.Price,
            PaymentDate = DateTime.UtcNow,
            Status = "Confirmed"
        };

        _context.Payments.Add(payment);
        await _context.SaveChangesAsync();

        return new SubscriptionDto
        {
            Id = subscription.Id,
            UserId = subscription.UserId,
            Plan = new PlanDto
            {
                Id = plan.Id,
                Name = plan.Name,
                Price = plan.Price,
                DurationDays = plan.DurationDays,
                Features = plan.Features
            },
            StartDate = subscription.StartDate,
            EndDate = subscription.EndDate,
            IsActive = subscription.IsActive,
            CancelledAt = subscription.CancelledAt,
            Payment = new PaymentDto
            {
                Id = payment.Id,
                Amount = payment.Amount,
                PaymentDate = payment.PaymentDate,
                Status = payment.Status
            }
        };
    }

    public async Task<SubscriptionDto?> GetActiveSubscriptionAsync(Guid userId)
    {
        return await _context.Subscriptions
            .Where(s => s.UserId == userId && s.IsActive)
            .Include(s => s.Plan)
            .Include(s => s.Payment)
            .Select(s => new SubscriptionDto
            {
                Id = s.Id,
                UserId = s.UserId,
                Plan = new PlanDto
                {
                    Id = s.Plan.Id,
                    Name = s.Plan.Name,
                    Price = s.Plan.Price,
                    DurationDays = s.Plan.DurationDays,
                    Features = s.Plan.Features
                },
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                IsActive = s.IsActive,
                CancelledAt = s.CancelledAt,
                Payment = s.Payment == null ? null : new PaymentDto
                {
                    Id = s.Payment.Id,
                    Amount = s.Payment.Amount,
                    PaymentDate = s.Payment.PaymentDate,
                    Status = s.Payment.Status
                }
            })
            .FirstOrDefaultAsync();
    }

    public async Task<List<SubscriptionDto>> GetSubscriptionHistoryAsync(Guid userId)
    {
        return await _context.Subscriptions
            .Where(s => s.UserId == userId)
            .Include(s => s.Plan)
            .Include(s => s.Payment)
            .OrderByDescending(s => s.StartDate)
            .Select(s => new SubscriptionDto
            {
                Id = s.Id,
                UserId = s.UserId,
                Plan = new PlanDto
                {
                    Id = s.Plan.Id,
                    Name = s.Plan.Name,
                    Price = s.Plan.Price,
                    DurationDays = s.Plan.DurationDays,
                    Features = s.Plan.Features
                },
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                IsActive = s.IsActive,
                CancelledAt = s.CancelledAt,
                Payment = s.Payment == null ? null : new PaymentDto
                {
                    Id = s.Payment.Id,
                    Amount = s.Payment.Amount,
                    PaymentDate = s.Payment.PaymentDate,
                    Status = s.CancelledAt.HasValue ? "Cancelled" : s.Payment.Status
                }
            })
            .ToListAsync();
    }

    public async Task<PaymentDto> ConfirmPaymentAsync(Guid paymentId)
    {
        var payment = await _context.Payments.FindAsync(paymentId)
            ?? throw new KeyNotFoundException("Payment not found.");

        payment.Status = "Confirmed";
        await _context.SaveChangesAsync();

        return new PaymentDto
        {
            Id = payment.Id,
            Amount = payment.Amount,
            PaymentDate = payment.PaymentDate,
            Status = payment.Status
        };
    }

    public async Task<AdminPaymentSummaryDto> GetAdminPaymentSummaryAsync()
    {
        var payments = await _context.Payments
            .Include(p => p.Subscription)
            .ThenInclude(s => s.Plan)
            .OrderByDescending(p => p.PaymentDate)
            .Select(p => new AdminPaymentDto
            {
                PaymentId = p.Id,
                SubscriptionId = p.SubscriptionId,
                UserId = p.Subscription.UserId,
                PlanName = p.Subscription.Plan.Name,
                Amount = p.Amount,
                PaymentDate = p.PaymentDate,
                Status = p.Status,
                IsActiveSubscription = p.Subscription.IsActive
            })
            .ToListAsync();

        var premiumUsersCount = await _context.Subscriptions
            .Include(s => s.Plan)
            .Where(s => s.IsActive && s.Plan.Price > 0)
            .Select(s => s.UserId)
            .Distinct()
            .CountAsync();

        return new AdminPaymentSummaryDto
        {
            Payments = payments,
            TotalAmountGenerated = payments
                .Where(p => p.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase))
                .Sum(p => p.Amount),
            PremiumUsersCount = premiumUsersCount
        };
    }

    public async Task FulfillSubscriptionAsync(Guid userId, Guid planId, string razorpayOrderId)
    {
        var plan = await _context.Plans.FindAsync(planId) ?? throw new KeyNotFoundException("Plan not found.");

        var existing = await _context.Subscriptions
            .Where(s => s.UserId == userId && s.IsActive)
            .ToListAsync();
        foreach (var sub in existing) sub.IsActive = false;

        var subscription = new Subscription
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            PlanId = plan.Id,
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(plan.DurationDays),
            IsActive = true,
            RazorpayOrderId = razorpayOrderId
        };
        _context.Subscriptions.Add(subscription);

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            SubscriptionId = subscription.Id,
            Amount = plan.Price,
            PaymentDate = DateTime.UtcNow,
            Status = "Confirmed"
        };
        _context.Payments.Add(payment);

        await _context.SaveChangesAsync();
    }

    public async Task CancelSubscriptionAsync(Guid subscriptionId)
    {
        var subscription = await _context.Subscriptions
            .Include(s => s.Payment)
            .FirstOrDefaultAsync(s => s.Id == subscriptionId)
            ?? throw new KeyNotFoundException("Subscription not found.");

        subscription.IsActive = false;
        subscription.CancelledAt = DateTime.UtcNow;
        if (subscription.Payment != null)
            subscription.Payment.Status = "Cancelled";

        await _context.SaveChangesAsync();
    }
}
