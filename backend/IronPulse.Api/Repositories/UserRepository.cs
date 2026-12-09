using IronPulse.Api.Data;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class UserRepository : CrudRepository<User>, IUserRepository
{
    public UserRepository(IDapperContext context) : base(context) { }

    protected override string TableName => "users";

    public Task<User?> GetByEmailAsync(string email)
        => QueryFirstOrDefaultAsync<User>(
            "SELECT * FROM users WHERE LOWER(email) = @Email",
            new { Email = email });

    public async Task<bool> ExistsByEmailAsync(string email)
        => await ExecuteScalarAsync<int>(
            "SELECT COUNT(*)::int FROM users WHERE LOWER(email) = @Email",
            new { Email = email }) > 0;

    public Task<User?> FindByOAuthOrEmailAsync(string provider, string subject, string email)
        => QueryFirstOrDefaultAsync<User>(
            """
            SELECT * FROM users
            WHERE (oauth_provider = @Provider AND oauth_subject = @Subject) OR LOWER(email) = @Email
            LIMIT 1
            """,
            new { Provider = provider, Subject = subject, Email = email });

    public Task<int> CreateAsync(
        string name,
        string email,
        string passwordHash,
        string role,
        string oauthProvider,
        string oauthSubject,
        string createdAt)
        => ExecuteScalarAsync<int>(
            """
            INSERT INTO users (name, email, password_hash, role, oauth_provider, oauth_subject, created_at)
            VALUES (@Name, @Email, @PasswordHash, @Role, @OAuthProvider, @OAuthSubject, @CreatedAt)
            RETURNING id
            """,
            new
            {
                Name = name,
                Email = email,
                PasswordHash = passwordHash,
                Role = role,
                OAuthProvider = oauthProvider,
                OAuthSubject = oauthSubject,
                CreatedAt = createdAt
            });

    public Task UpdateOAuthAsync(int id, string provider, string subject)
        => ExecuteAsync(
            "UPDATE users SET oauth_provider = @Provider, oauth_subject = @Subject WHERE id = @Id",
            new { Id = id, Provider = provider, Subject = subject });
}
