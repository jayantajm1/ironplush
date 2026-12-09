using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public interface IUserRepository : IBaseRepository<User>
{
    Task<User?> GetByEmailAsync(string email);
    Task<bool> ExistsByEmailAsync(string email);
    Task<User?> FindByOAuthOrEmailAsync(string provider, string subject, string email);
    Task<int> CreateAsync(
        string name,
        string email,
        string passwordHash,
        string role,
        string oauthProvider,
        string oauthSubject,
        string createdAt);
    Task UpdateOAuthAsync(int id, string provider, string subject);
}
