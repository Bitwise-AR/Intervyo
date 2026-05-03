using System.Security.Claims;
using IdentityService.DTOs;
using IdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request)
    {
        _logger.LogInformation("Registering user with email: {Email}", request.Email);
        var response = await _authService.RegisterAsync(request);
        _logger.LogInformation("User registered successfully: {UserId}", response.UserId);
        return CreatedAtAction(nameof(Profile), new { }, response);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        _logger.LogInformation("Login attempt for email: {Email}", request.Email);
        var response = await _authService.LoginAsync(request);
        _logger.LogInformation("User logged in successfully: {UserId}", response.UserId);
        return Ok(response);
    }

    [Authorize]
    [HttpGet("profile")]
    public async Task<ActionResult<UserProfileResponse>> Profile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            _logger.LogWarning("Unauthorized access to profile endpoint");
            return Unauthorized();
        }

        _logger.LogInformation("Fetching profile for user: {UserId}", userId);
        var profile = await _authService.GetProfileAsync(Guid.Parse(userId));
        return Ok(profile);
    }

    [Authorize]
    [HttpPatch("profile")]
    public async Task<ActionResult<UserProfileResponse>> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            _logger.LogWarning("Unauthorized access to profile update endpoint");
            return Unauthorized();
        }

        _logger.LogInformation("Updating profile for user: {UserId}", userId);
        var profile = await _authService.UpdateProfileAsync(Guid.Parse(userId), request);
        return Ok(profile);
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            _logger.LogWarning("Unauthorized access to change password endpoint");
            return Unauthorized();
        }

        _logger.LogInformation("Changing password for user: {UserId}", userId);
        await _authService.ChangePasswordAsync(Guid.Parse(userId), request);
        return Ok(new { message = "Password changed successfully." });
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        _logger.LogInformation("Password reset OTP requested for email: {Email}", request.Email);
        await _authService.RequestPasswordResetOtpAsync(request);
        _logger.LogInformation("Password reset OTP sent to email: {Email}", request.Email);
        return Ok(new { message = "OTP sent to your email" });
    }

    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request)
    {
        _logger.LogInformation("OTP verification requested for email: {Email}", request.Email);
        await _authService.VerifyPasswordResetOtpAsync(request);
        _logger.LogInformation("OTP verification successful for email: {Email}", request.Email);
        return Ok(new { message = "OTP verified successfully." });
    }

    [HttpPost("reset-password")]
    public async Task<ActionResult<AuthResponse>> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        _logger.LogInformation("Password reset attempt for email: {Email}", request.Email);
        var response = await _authService.ResetPasswordWithOtpAsync(request);
        _logger.LogInformation("Password reset successful for user: {UserId}", response.UserId);
        return Ok(response);
    }

    [HttpPost("{userId}/add-credits")]
    public async Task<IActionResult> AddCredits(Guid userId, [FromBody] int amount)
    {
        _logger.LogInformation("Adding {Amount} credits to user {UserId}", amount, userId);
        await _authService.AddCreditsAsync(userId, amount);
        return Ok(new { message = "Credits added successfully" });
    }

    [HttpPost("{userId}/deduct-credits")]
    public async Task<IActionResult> DeductCredits(Guid userId, [FromBody] int amount)
    {
        _logger.LogInformation("Deducting {Amount} credits from user {UserId}", amount, userId);
        try 
        {
            await _authService.DeductCreditsAsync(userId, amount);
            return Ok(new { message = "Credits deducted successfully" });
        }
        catch(InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{userId}/reset-credits")]
    public async Task<IActionResult> ResetCredits(Guid userId)
    {
        _logger.LogInformation("Resetting credits to free-tier default for user {UserId}", userId);
        await _authService.ResetCreditsAsync(userId);
        return Ok(new { message = "Credits reset successfully" });
    }

    [Authorize]
    [HttpDelete("delete-account")]
    public async Task<IActionResult> DeleteAccount()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            _logger.LogWarning("Unauthorized access to delete account endpoint");
            return Unauthorized();
        }

        _logger.LogInformation("User requested account deletion: {UserId}", userId);
        await _authService.DeleteAccountAsync(Guid.Parse(userId));
        return Ok(new { message = "Account deleted successfully." });
    }
}
