using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.EntityFrameworkCore;
using SubscriptionService.Data;
using SubscriptionService.Middleware;
using SubscriptionService.Repositories;
using SubscriptionService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<SubscriptionDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// Email Service Configuration
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<IEmailService, EmailService>();

// DI
builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
builder.Services.AddScoped<ISubscriptionService, SubscriptionServiceImpl>();
builder.Services.AddSingleton<RabbitMQPublisher>(sp => new RabbitMQPublisher(builder.Configuration));

builder.Services.AddHttpClient<IIdentityClient, IdentityClient>(client =>
{
    var identityBaseUrl = builder.Configuration["IdentityServiceBaseUrl"] ?? "http://localhost:5001/";
    client.BaseAddress = new Uri(identityBaseUrl.TrimEnd('/') + "/");
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SubscriptionDbContext>();
    await db.Database.MigrateAsync();
    await SeedPlansAsync(db);
}

app.UseMiddleware<ErrorHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();

static async Task SeedPlansAsync(SubscriptionDbContext db)
{
    var plans = new[]
    {
        new SubscriptionService.Models.Entities.Plan
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            Name = "Free",
            Price = 0m,
            DurationDays = 30,
            Features = "[\"5 assessments/month\",\"Basic analytics\"]",
            StripePriceId = null
        },
        new SubscriptionService.Models.Entities.Plan
        {
            Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
            Name = "Premium Monthly",
            Price = 499m,
            DurationDays = 30,
            Features = "[\"Unlimited assessments\",\"Mock interviews\",\"Detailed analytics\",\"Priority support\"]",
            StripePriceId = "price_mock_premium_monthly"
        },
        new SubscriptionService.Models.Entities.Plan
        {
            Id = Guid.Parse("55555555-5555-5555-5555-555555555555"),
            Name = "Premium Yearly",
            Price = 4999m,
            DurationDays = 365,
            Features = "[\"Unlimited assessments\",\"Mock interviews\",\"Detailed analytics\",\"Priority support\"]",
            StripePriceId = "price_mock_premium_yearly"
        }
    };

    foreach (var plan in plans)
    {
        var existing = await db.Plans.FirstOrDefaultAsync(p => p.Id == plan.Id || p.Name == plan.Name);
        if (existing == null)
        {
            db.Plans.Add(plan);
            continue;
        }

        existing.Name = plan.Name;
        existing.Price = plan.Price;
        existing.DurationDays = plan.DurationDays;
        existing.Features = plan.Features;
        existing.StripePriceId = plan.StripePriceId;
    }

    var monthlyPlanId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    var monthlySubscriptions = await db.Subscriptions
        .Where(s => s.PlanId == monthlyPlanId && s.IsActive && EF.Functions.DateDiffDay(s.StartDate, s.EndDate) > 31)
        .ToListAsync();

    foreach (var subscription in monthlySubscriptions)
        subscription.EndDate = subscription.StartDate.AddDays(30);

    await db.SaveChangesAsync();
}
