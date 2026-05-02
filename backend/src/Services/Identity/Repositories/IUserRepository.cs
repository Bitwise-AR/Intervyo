using IdentityService.Models.Entities;

namespace IdentityService.Repositories;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdAsync(Guid id);
    Task<User> CreateAsync(User user);
    Task AddUserRoleAsync(UserRole userRole);
    Task<List<string>> GetUserRolesAsync(Guid userId);
    Task<bool> EmailExistsAsync(string email);
    Task UpdateAsync(User user);
}
