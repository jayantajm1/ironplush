using IronPulse.Api.Models;

namespace IronPulse.Api.Services;

public interface IAuthService
{
    string GetJwtSecret();
    string SignToken(AuthUserDto user);
    Task<(string Token, AuthUserDto User)?> AuthenticateStaffAsync(string email, string password);
    Task<(string Token, AuthUserDto User)> RegisterMemberAsync(
        string fullName, string phone, string pin, string? email, string? goal, int? planId, bool whatsappOptIn);
    Task<(string Token, AuthUserDto User)> RegisterStaffAsync(string name, string email, string password);
    Task<(bool GoogleConfigured, string GoogleId, string GoogleSecret, bool GithubConfigured, string GithubId, string GithubSecret)> GetOAuthConfigAsync();
    string SignOAuthState(string provider, string role, string redirectOrigin);
    (string Provider, string Role, string Origin) VerifyOAuthState(string stateToken);
    Task<(string Token, AuthUserDto User)> FindOrProvisionOAuthUserAsync(
        string provider, string subject, string role, string email, string name);
    Task<(string Subject, string Email, string Name)> ExchangeOAuthCodeAsync(
        string provider, string code, string redirectUri, string clientId, string clientSecret);
}
