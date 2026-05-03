using System.Security.Claims;
using IdentityService.Services;

namespace IdentityService.Middleware;

public class UserStatusMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<UserStatusMiddleware> _logger;

    public UserStatusMiddleware(RequestDelegate next, ILogger<UserStatusMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IAuthService authService)
    {
        // Skip check for auth endpoints (login, register, forgot-password, etc.)
        var path = context.Request.Path.Value?.ToLower();
        if (path != null && (
            path.Contains("/api/auth/login") || 
            path.Contains("/api/auth/register") || 
            path.Contains("/api/auth/forgot-password") || 
            path.Contains("/api/auth/verify-otp") || 
            path.Contains("/api/auth/reset-password")))
        {
            await _next(context);
            return;
        }

        var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(userIdClaim, out var userId))
        {
            var isActive = await authService.ValidateUserStatusAsync(userId);
            if (!isActive)
            {
                _logger.LogWarning("Blocking request from deactivated or non-existent user {UserId}", userId);
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { message = "Account is deactivated or does not exist." });
                return;
            }
        }

        await _next(context);
    }
}
