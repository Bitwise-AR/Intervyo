namespace IdentityService.Models.Entities;

public class User
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? OtpCode { get; set; }
    public DateTime? OtpExpiry { get; set; }
    public int Credits { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
