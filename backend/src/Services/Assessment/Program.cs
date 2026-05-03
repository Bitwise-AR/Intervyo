using AssessmentService.Data;
using AssessmentService.Middleware;
using AssessmentService.Repositories;
using AssessmentService.Services;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// EF Core
builder.Services.AddDbContext<AssessmentDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Secret"]!))
    };
});

builder.Services.AddAuthorization();

// FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// DI
builder.Services.AddScoped<IAssessmentRepository, AssessmentRepository>();
builder.Services.AddScoped<IAssessmentService, AssessmentServiceImpl>();
builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.AddHttpClient<ISubscriptionClient, SubscriptionClient>(client =>
{
    var subscriptionBaseUrl = builder.Configuration["SubscriptionServiceBaseUrl"] ?? "http://localhost:5004/";
    client.BaseAddress = new Uri(subscriptionBaseUrl.TrimEnd('/') + "/");
});

builder.Services.AddHttpClient<IIdentityClient, IdentityClient>(client =>
{
    var identityBaseUrl = builder.Configuration["IdentityServiceBaseUrl"] ?? "http://localhost:5001/";
    client.BaseAddress = new Uri(identityBaseUrl.TrimEnd('/') + "/");
});

// Email Configuration
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));

builder.Services.AddHttpClient<IGeminiService, GeminiService>();


// Controllers + Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AssessmentDbContext>();
    await db.Database.MigrateAsync();
    await db.Database.ExecuteSqlRawAsync("""
        IF COL_LENGTH('dbo.QuizAttempts', 'AutoSubmittedByProctor') IS NULL
            ALTER TABLE dbo.QuizAttempts ADD AutoSubmittedByProctor bit NOT NULL CONSTRAINT DF_QuizAttempts_AutoSubmittedByProctor DEFAULT(0);

        IF COL_LENGTH('dbo.QuizAttempts', 'ProctorNotes') IS NULL
            ALTER TABLE dbo.QuizAttempts ADD ProctorNotes nvarchar(1000) NOT NULL CONSTRAINT DF_QuizAttempts_ProctorNotes DEFAULT('');

        IF COL_LENGTH('dbo.QuizAttempts', 'ProctorWarnings') IS NULL
            ALTER TABLE dbo.QuizAttempts ADD ProctorWarnings int NOT NULL CONSTRAINT DF_QuizAttempts_ProctorWarnings DEFAULT(0);
        """);
}

app.UseMiddleware<ErrorHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
