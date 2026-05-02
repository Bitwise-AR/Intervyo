using IdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/admin/users")]
public class AdminUsersController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AdminUsersController> _logger;

    public AdminUsersController(IAuthService authService, ILogger<AdminUsersController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllUsers()
    {
        _logger.LogInformation("Admin requested list of all users");
        var users = await _authService.GetAllUsersAsync();
        return Ok(users);
    }

    [HttpPost("{userId}/deactivate")]
    public async Task<IActionResult> DeactivateUser(Guid userId)
    {
        _logger.LogInformation("Admin requested deactivation for user {UserId}", userId);
        await _authService.DeactivateUserAsync(userId);
        return Ok(new { message = "User has been deactivated." });
    }

    [HttpPost("{userId}/activate")]
    public async Task<IActionResult> ActivateUser(Guid userId)
    {
        _logger.LogInformation("Admin requested activation for user {UserId}", userId);
        await _authService.ActivateUserAsync(userId);
        return Ok(new { message = "User has been activated." });
    }

    [HttpPost("{userId}/promote")]
    public async Task<IActionResult> PromoteUserToAdmin(Guid userId)
    {
        _logger.LogInformation("Admin requested promotion for user {UserId}", userId);
        await _authService.PromoteUserToAdminAsync(userId);
        return Ok(new { message = "User has been promoted to admin." });
    }

    [HttpDelete("{userId}")]
    public async Task<IActionResult> DeleteUser(Guid userId)
    {
        _logger.LogInformation("Admin requested deletion for user {UserId}", userId);
        await _authService.DeleteUserAsync(userId);
        return Ok(new { message = "User has been deleted." });
    }
}
