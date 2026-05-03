using System.Text;
using FluentValidation;
using FluentValidation.AspNetCore;
using IdentityService.Data;
using IdentityService.Middleware;
using IdentityService.Repositories;
using IdentityService.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// EF Core
builder.Services.AddDbContext<IdentityDbContext>(options =>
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
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<IEmailService, EmailService>();

// Controllers + Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    await db.Database.MigrateAsync();
    await SeedOwnerAdminAsync(db);
}

// Middleware
app.UseMiddleware<ErrorHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseMiddleware<UserStatusMiddleware>();
app.UseAuthorization();

app.MapControllers();

app.Run();

static async Task SeedOwnerAdminAsync(IdentityDbContext db)
{
    const string adminEmail = "rajayush1412@gmail.com";
    var adminRole = await db.Roles.FirstOrDefaultAsync(r => r.Name == "Admin");
    if (adminRole == null)
    {
        adminRole = new IdentityService.Models.Entities.Role { Id = Guid.NewGuid(), Name = "Admin" };
        db.Roles.Add(adminRole);
        await db.SaveChangesAsync();
    }

    var candidateRole = await db.Roles.FirstOrDefaultAsync(r => r.Name == "Candidate");
    if (candidateRole == null)
    {
        candidateRole = new IdentityService.Models.Entities.Role { Id = Guid.NewGuid(), Name = "Candidate" };
        db.Roles.Add(candidateRole);
        await db.SaveChangesAsync();
    }

    var owner = await db.Users
        .Include(u => u.UserRoles)
        .FirstOrDefaultAsync(u => u.Email == adminEmail);

    if (owner == null)
    {
        owner = new IdentityService.Models.Entities.User
        {
            Id = Guid.NewGuid(),
            FullName = "Raj Ayush",
            Email = adminEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@12345"),
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(owner);
        await db.SaveChangesAsync();
    }

    if (!owner.UserRoles.Any(ur => ur.RoleId == adminRole.Id))
    {
        db.UserRoles.Add(new IdentityService.Models.Entities.UserRole
        {
            UserId = owner.Id,
            RoleId = adminRole.Id
        });
    }

    await db.SaveChangesAsync();
}
