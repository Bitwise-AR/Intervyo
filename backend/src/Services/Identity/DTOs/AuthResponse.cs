namespace IdentityService.DTOs;

public class AuthResponse
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public int Credits { get; set; }
    public List<string> Roles { get; set; } = new();
}
