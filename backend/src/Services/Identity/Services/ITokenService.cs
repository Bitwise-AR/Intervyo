using IdentityService.DTOs;

namespace IdentityService.Services;

public interface ITokenService
{
    string GenerateToken(Guid userId, string email, List<string> roles);
}
