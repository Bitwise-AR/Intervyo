using IdentityService.DTOs;
using IdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Controllers;

[ApiController]
[Route("api/admin/auth")]
public class AdminAuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AdminAuthController> _logger;

    public AdminAuthController(IAuthService authService, ILogger<AdminAuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> RegisterAdmin([FromBody] RegisterRequest request)
    {
        _logger.LogInformation("Registering admin user with email: {Email}", request.Email);
        var response = await _authService.RegisterAdminAsync(request);
        _logger.LogInformation("Admin user registered successfully: {UserId}", response.UserId);
        return CreatedAtAction(nameof(Dashboard), new { }, response);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> LoginAdmin([FromBody] LoginRequest request)
    {
        _logger.LogInformation("Admin login attempt for email: {Email}", request.Email);
        var response = await _authService.LoginAsync(request);
        if (!response.Roles.Contains("Admin"))
            return Forbid();
        _logger.LogInformation("Admin user logged in successfully: {UserId}", response.UserId);
        return Ok(response);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("dashboard")]
    public ActionResult<object> Dashboard()
    {
        _logger.LogInformation("Admin dashboard accessed");
        return Ok(new { message = "Welcome to Admin Dashboard", timestamp = DateTime.UtcNow });
    }
}
