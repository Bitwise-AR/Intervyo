namespace IdentityService.DTOs;

public class UserProfileResponse
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public string Role { get; set; } = "Candidate";
    public string Status { get; set; } = "Active";
    public int Credits { get; set; }
    public DateTime CreatedAt { get; set; }
}
