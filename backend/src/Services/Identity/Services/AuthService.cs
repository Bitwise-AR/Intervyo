using IdentityService.Data;
using IdentityService.DTOs;
using IdentityService.Models.Entities;
using IdentityService.Repositories;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Services;

public class AuthService : IAuthService
{
    private const string AdminEmail = "rajayush1412@gmail.com";
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly IEmailService _emailService;
    private readonly IdentityDbContext _context;

    public AuthService(IUserRepository userRepository, ITokenService tokenService, IEmailService emailService, IdentityDbContext context)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _emailService = emailService;
        _context = context;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (await _userRepository.EmailExistsAsync(request.Email))
            throw new InvalidOperationException("Email is already registered.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName,
            Email = request.Email.ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            CreatedAt = DateTime.UtcNow,
            Credits = 30
        };

        await _userRepository.CreateAsync(user);
        var primaryRole = user.Email.Equals(AdminEmail, StringComparison.OrdinalIgnoreCase) ? "Admin" : "Candidate";
        await EnsureUserHasRoleAsync(user, primaryRole);

        var roles = new List<string> { primaryRole };
        var token = _tokenService.GenerateToken(user.Id, user.Email, roles);

        // Send welcome email
        await _emailService.SendWelcomeEmailAsync(user.Email, user.FullName);

        return new AuthResponse
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Token = token,
            Credits = user.Credits,
            Roles = roles
        };
    }

    public async Task<AuthResponse> RegisterAdminAsync(RegisterRequest request)
    {
        if (!request.Email.Equals(AdminEmail, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only the configured owner account can be an administrator.");

        if (await _userRepository.EmailExistsAsync(request.Email))
            throw new InvalidOperationException("Email is already registered.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName,
            Email = request.Email.ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            CreatedAt = DateTime.UtcNow,
            Credits = 30
        };

        await _userRepository.CreateAsync(user);
        await EnsureUserHasRoleAsync(user, "Admin");

        var roles = new List<string> { "Admin" };
        var token = _tokenService.GenerateToken(user.Id, user.Email, roles);

        // Send welcome email
        await _emailService.SendWelcomeEmailAsync(user.Email, user.FullName);

        return new AuthResponse
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Token = token,
            Credits = user.Credits,
            Roles = roles
        };
    }
    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email.ToLowerInvariant());
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        if (user.UserRoles.Any(ur => ur.Role.Name == "Inactive"))
            throw new UnauthorizedAccessException("User account is deactivated.");

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        var token = _tokenService.GenerateToken(user.Id, user.Email, roles);

        return new AuthResponse
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Token = token,
            Credits = user.Credits,
            Roles = roles
        };
    }

    public async Task<UserProfileResponse> GetProfileAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        return new UserProfileResponse
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Roles = user.UserRoles.Select(ur => ur.Role.Name).ToList(),
            Role = GetPrimaryRole(user),
            Status = GetStatus(user),
            Credits = user.Credits,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<UserProfileResponse> UpdateProfileAsync(Guid userId, UpdateProfileRequest request)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        var fullName = request.FullName.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
            throw new InvalidOperationException("Full name and email are required.");

        if (!user.Email.Equals(email, StringComparison.OrdinalIgnoreCase))
        {
            var existingUser = await _userRepository.GetByEmailAsync(email);
            if (existingUser != null && existingUser.Id != user.Id)
                throw new InvalidOperationException("Email is already registered.");
        }

        user.FullName = fullName;
        user.Email = email;
        await _userRepository.UpdateAsync(user);

        return await GetProfileAsync(user.Id);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        if (string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
            throw new InvalidOperationException("Current password and new password are required.");

        if (request.NewPassword.Length < 8)
            throw new InvalidOperationException("New password must be at least 8 characters.");

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedAccessException("Current password is incorrect.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.OtpCode = null;
        user.OtpExpiry = null;
        await _userRepository.UpdateAsync(user);
    }

    public async Task RequestPasswordResetOtpAsync(ForgotPasswordRequest request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email.ToLowerInvariant());
        if (user == null)
            throw new KeyNotFoundException("User not found.");

        // Generate 6-digit OTP
        var otpCode = new Random().Next(100000, 999999).ToString();
        var otpExpiry = DateTime.UtcNow.AddMinutes(10);

        user.OtpCode = otpCode;
        user.OtpExpiry = otpExpiry;

        await _userRepository.UpdateAsync(user);

        await _emailService.SendOtpEmailAsync(user.Email, otpCode);
    }

    public async Task VerifyPasswordResetOtpAsync(VerifyOtpRequest request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email.ToLowerInvariant());
        if (user == null)
            throw new KeyNotFoundException("User not found.");

        if (user.OtpCode != request.OtpCode || user.OtpExpiry < DateTime.UtcNow)
            throw new InvalidOperationException("Invalid or expired OTP.");
    }

    public async Task<AuthResponse> ResetPasswordWithOtpAsync(ResetPasswordRequest request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email.ToLowerInvariant());
        if (user == null)
            throw new KeyNotFoundException("User not found.");

        if (user.OtpCode != request.OtpCode || user.OtpExpiry < DateTime.UtcNow)
            throw new InvalidOperationException("Invalid or expired OTP.");

        // Update password
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.OtpCode = null;
        user.OtpExpiry = null;

        await _userRepository.UpdateAsync(user);

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        var token = _tokenService.GenerateToken(user.Id, user.Email, roles);

        return new AuthResponse
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Token = token,
            Credits = user.Credits,
            Roles = roles
        };
    }

    public async Task DeactivateUserAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        await EnsureUserHasRoleAsync(user, "Inactive");
        await _emailService.SendAccountDeactivatedEmailAsync(user.Email, user.FullName);
    }

    public async Task ActivateUserAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        var inactiveRoles = user.UserRoles.Where(ur => ur.Role.Name == "Inactive").ToList();
        if (inactiveRoles.Count == 0)
            return;

        _context.UserRoles.RemoveRange(inactiveRoles);
        await _context.SaveChangesAsync();
        await _emailService.SendAccountReactivatedEmailAsync(user.Email, user.FullName);
    }

    public async Task PromoteUserToAdminAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        await EnsureUserHasRoleAsync(user, "Admin");
    }

    public async Task DeleteUserAsync(Guid userId)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new KeyNotFoundException("User not found.");

        var email = user.Email;
        var fullName = user.FullName;

        _context.UserRoles.RemoveRange(user.UserRoles);
        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        await _emailService.SendAccountDeletedEmailAsync(email, fullName);
    }

    private async Task EnsureUserHasRoleAsync(User user, string roleName)
    {
        var role = await GetOrCreateRoleAsync(roleName);
        if (!user.UserRoles.Any(ur => ur.RoleId == role.Id))
        {
            _context.UserRoles.Add(new UserRole
            {
                UserId = user.Id,
                RoleId = role.Id
            });
            await _context.SaveChangesAsync();
        }
    }

    private async Task<Role> GetOrCreateRoleAsync(string roleName)
    {
        var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
        if (role != null)
            return role;

        role = new Role { Id = Guid.NewGuid(), Name = roleName };
        _context.Roles.Add(role);
        await _context.SaveChangesAsync();
        return role;
    }

    public async Task<List<UserProfileResponse>> GetAllUsersAsync()
    {
        var users = await _context.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).ToListAsync();
        return users.Select(u => new UserProfileResponse
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email,
            Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList(),
            Role = GetPrimaryRole(u),
            Status = GetStatus(u),
            Credits = u.Credits,
            CreatedAt = u.CreatedAt
        }).ToList();
    }

    private static string GetPrimaryRole(User user)
    {
        return user.UserRoles.Any(ur => ur.Role.Name == "Admin") ? "Admin" : "Candidate";
    }

    private static string GetStatus(User user)
    {
        return user.UserRoles.Any(ur => ur.Role.Name == "Inactive") ? "Deactivated" : "Active";
    }

    public async Task AddCreditsAsync(Guid userId, int amount)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");
        
        user.Credits += amount;
        await _userRepository.UpdateAsync(user);
    }

    public async Task DeductCreditsAsync(Guid userId, int amount)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");
            
        if (user.Credits < amount)
            throw new InvalidOperationException("Insufficient credits.");
            
        user.Credits -= amount;
        await _userRepository.UpdateAsync(user);
    }

    public async Task ResetCreditsAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        user.Credits = 30; // Reset to free-tier default
        await _userRepository.UpdateAsync(user);
    }

    public async Task DeleteAccountAsync(Guid userId)
    {
        await DeleteUserAsync(userId);
    }

    public async Task<bool> ValidateUserStatusAsync(Guid userId)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return false;

        // Check if user has Inactive role
        return !user.UserRoles.Any(ur => ur.Role.Name == "Inactive");
    }
}
