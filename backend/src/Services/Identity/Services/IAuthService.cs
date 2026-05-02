using IdentityService.DTOs;

namespace IdentityService.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> RegisterAdminAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<UserProfileResponse> GetProfileAsync(Guid userId);
    Task<UserProfileResponse> UpdateProfileAsync(Guid userId, UpdateProfileRequest request);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request);
    Task DeactivateUserAsync(Guid userId);
    Task ActivateUserAsync(Guid userId);
    Task PromoteUserToAdminAsync(Guid userId);
    Task DeleteUserAsync(Guid userId);
    Task RequestPasswordResetOtpAsync(ForgotPasswordRequest request);
    Task<AuthResponse> ResetPasswordWithOtpAsync(ResetPasswordRequest request);
    Task<List<UserProfileResponse>> GetAllUsersAsync();
}
