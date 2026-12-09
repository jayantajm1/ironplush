using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using IronPulse.Api.Models;
using IronPulse.Api.Repositories;
using IronPulse.Api.Utils;
using Microsoft.IdentityModel.Tokens;

namespace IronPulse.Api.Services;

public class HttpStatusException : Exception
{
    public int StatusCode { get; }
    public HttpStatusException(int statusCode, string message) : base(message) => StatusCode = statusCode;
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IMemberRepository _memberRepo;
    private readonly IPlanRepository _planRepo;
    private readonly ISettingsService _settings;
    private readonly IMemberService _members;
    private readonly IWhatsAppService _whatsapp;
    private readonly IConfiguration _config;
    private readonly IHttpClientFactory _httpClientFactory;

    public AuthService(
        IUserRepository userRepo,
        IMemberRepository memberRepo,
        IPlanRepository planRepo,
        ISettingsService settings,
        IMemberService members,
        IWhatsAppService whatsapp,
        IConfiguration config,
        IHttpClientFactory httpClientFactory)
    {
        _userRepo = userRepo;
        _memberRepo = memberRepo;
        _planRepo = planRepo;
        _settings = settings;
        _members = members;
        _whatsapp = whatsapp;
        _config = config;
        _httpClientFactory = httpClientFactory;
    }

    public string GetJwtSecret()
    {
        var secret = _config["Jwt:Secret"];
        return string.IsNullOrWhiteSpace(secret)
            ? throw new InvalidOperationException("Configuration 'Jwt:Secret' is required in appsettings.json.")
            : secret;
    }

    public string SignToken(AuthUserDto user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(GetJwtSecret()));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, user.Role),
        };
        if (user.MemberId.HasValue)
            claims.Add(new Claim("memberId", user.MemberId.Value.ToString()));
        if (!string.IsNullOrEmpty(user.MemberCode))
            claims.Add(new Claim("memberCode", user.MemberCode));

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task<(string Token, AuthUserDto User)?> AuthenticateStaffAsync(string email, string password)
    {
        var cleanEmail = email.Trim().ToLowerInvariant();
        var user = await _userRepo.GetByEmailAsync(cleanEmail);
        if (user is null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            return null;

        var dto = new AuthUserDto(user.Id, user.Email, user.Name, user.Role);
        return (SignToken(dto), dto);
    }

    public async Task<(string Token, AuthUserDto User)> RegisterMemberAsync(
        string fullName, string phone, string pin, string? email, string? goal, int? planId, bool whatsappOptIn)
    {
        var normalizedPhone = DateHelper.NormalizePhone(phone);
        var cleanEmail = email?.Trim().ToLowerInvariant() ?? "";

        if (await _memberRepo.ExistsByPhoneAsync(normalizedPhone))
            throw new HttpStatusException(409, "A member with this phone number already exists");

        if (!string.IsNullOrEmpty(cleanEmail) && await _memberRepo.ExistsByEmailAsync(cleanEmail))
            throw new HttpStatusException(409, "A member with this email already exists");

        var targetPlanId = planId ?? await _planRepo.GetFirstActivePlanIdAsync()
            ?? throw new HttpStatusException(400, "No active membership plans available");

        var member = await _members.CreateMemberAsync(
            fullName, normalizedPhone, targetPlanId, cleanEmail, null, goal, null, null, null, null, whatsappOptIn,
            "Self-registered via mobile app", pin);

        if (member.WhatsappOptIn == 1)
        {
            var cfg = await _settings.GetSettingsAsync();
            await _whatsapp.SendMessageAsync(new SendWhatsAppInput(
                member.Id, member.FullName, member.Phone, "welcome",
                $"Welcome to {cfg.GymName}, {member.FullName}! Your Member ID is {member.MemberCode} ({member.PlanName}, valid until {member.SubscriptionEnd})."));
        }

        var user = new AuthUserDto(
            member.Id,
            string.IsNullOrEmpty(member.Email) ? $"{member.MemberCode.ToLowerInvariant()}@member.ironpulse.fit" : member.Email,
            member.FullName,
            "member",
            member.Id,
            member.MemberCode);
        return (SignToken(user), user);
    }

    public async Task<(string Token, AuthUserDto User)> RegisterStaffAsync(string name, string email, string password)
    {
        var cleanEmail = email.Trim().ToLowerInvariant();
        if (await _userRepo.ExistsByEmailAsync(cleanEmail))
            throw new HttpStatusException(409, "A staff account with this email already exists");

        var id = await _userRepo.CreateAsync(
            name.Trim(),
            cleanEmail,
            BCrypt.Net.BCrypt.HashPassword(password),
            "admin",
            "",
            "",
            DateHelper.NowIsoLocal());

        var user = new AuthUserDto(id, cleanEmail, name.Trim(), "admin");
        return (SignToken(user), user);
    }

    public async Task<(bool GoogleConfigured, string GoogleId, string GoogleSecret, bool GithubConfigured, string GithubId, string GithubSecret)> GetOAuthConfigAsync()
    {
        var cfg = await _settings.GetSettingsAsync();
        var gId = Environment.GetEnvironmentVariable("GOOGLE_CLIENT_ID") ?? cfg.GoogleClientId;
        var gSecret = Environment.GetEnvironmentVariable("GOOGLE_CLIENT_SECRET") ?? cfg.GoogleClientSecret;
        var ghId = Environment.GetEnvironmentVariable("GITHUB_CLIENT_ID") ?? cfg.GithubClientId;
        var ghSecret = Environment.GetEnvironmentVariable("GITHUB_CLIENT_SECRET") ?? cfg.GithubClientSecret;
        return (!string.IsNullOrEmpty(gId) && !string.IsNullOrEmpty(gSecret), gId, gSecret,
            !string.IsNullOrEmpty(ghId) && !string.IsNullOrEmpty(ghSecret), ghId, ghSecret);
    }

    public string SignOAuthState(string provider, string role, string redirectOrigin)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(GetJwtSecret()));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            claims: new[]
            {
                new Claim("provider", provider),
                new Claim("role", role),
                new Claim("origin", redirectOrigin),
            },
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public (string Provider, string Role, string Origin) VerifyOAuthState(string stateToken)
    {
        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(stateToken, new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(GetJwtSecret())),
        }, out _);
        return (
            principal.FindFirstValue("provider") ?? "",
            principal.FindFirstValue("role") ?? "member",
            principal.FindFirstValue("origin") ?? "");
    }

    public async Task<(string Token, AuthUserDto User)> FindOrProvisionOAuthUserAsync(
        string provider, string subject, string role, string email, string name)
    {
        var cleanEmail = email.Trim().ToLowerInvariant();
        var displayName = string.IsNullOrWhiteSpace(name) ? cleanEmail.Split('@')[0] : name.Trim();

        if (role == "staff")
        {
            var staff = await _userRepo.FindByOAuthOrEmailAsync(provider, subject, cleanEmail);

            if (staff is null)
            {
                var id = await _userRepo.CreateAsync(
                    displayName,
                    cleanEmail,
                    BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N")),
                    "admin",
                    provider,
                    subject,
                    DateHelper.NowIsoLocal());
                staff = new User { Id = id, Name = displayName, Email = cleanEmail, Role = "admin" };
            }
            else if (string.IsNullOrEmpty(staff.OAuthProvider))
            {
                await _userRepo.UpdateOAuthAsync(staff.Id, provider, subject);
            }

            var u = new AuthUserDto(staff.Id, staff.Email, staff.Name, staff.Role);
            return (SignToken(u), u);
        }

        var member = await _memberRepo.FindByOAuthOrEmailAsync(provider, subject, cleanEmail);

        if (member is not null)
        {
            if (string.IsNullOrEmpty(member.OAuthProvider))
            {
                await _memberRepo.UpdateOAuthAsync(member.Id, provider, subject);
            }
            var mu = new AuthUserDto(member.Id, string.IsNullOrEmpty(member.Email) ? cleanEmail : member.Email,
                member.FullName, "member", member.Id, member.MemberCode);
            return (SignToken(mu), mu);
        }

        var firstPlanId = await _planRepo.GetFirstActivePlanIdAsync()
            ?? throw new HttpStatusException(400, "No active membership plans available");

        var syntheticPhone = $"OAUTH-{Guid.NewGuid():N}"[..14].ToUpperInvariant();
        var created = await _members.CreateMemberAsync(
            displayName, syntheticPhone, firstPlanId, cleanEmail, null, "General Fitness",
            null, null, null, null, false, $"Signed up via {provider} OAuth2");

        await _memberRepo.UpdateOAuthAsync(created.Id, provider, subject);

        var newUser = new AuthUserDto(created.Id, cleanEmail, created.FullName, "member", created.Id, created.MemberCode);
        return (SignToken(newUser), newUser);
    }

    public async Task<(string Subject, string Email, string Name)> ExchangeOAuthCodeAsync(
        string provider, string code, string redirectUri, string clientId, string clientSecret)
    {
        var client = _httpClientFactory.CreateClient();
        if (provider == "google")
        {
            using var tokenResp = await client.PostAsync("https://oauth2.googleapis.com/token",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["code"] = code,
                    ["client_id"] = clientId,
                    ["client_secret"] = clientSecret,
                    ["redirect_uri"] = redirectUri,
                    ["grant_type"] = "authorization_code"
                }));
            var tokenJson = JsonDocument.Parse(await tokenResp.Content.ReadAsStringAsync());
            if (!tokenResp.IsSuccessStatusCode || !tokenJson.RootElement.TryGetProperty("access_token", out var atEl))
                throw new HttpStatusException(400, "Google token exchange failed");

            using var userReq = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v3/userinfo");
            userReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", atEl.GetString());
            using var userResp = await client.SendAsync(userReq);
            var profile = JsonDocument.Parse(await userResp.Content.ReadAsStringAsync()).RootElement;
            var email = profile.TryGetProperty("email", out var em) ? em.GetString() : null;
            var sub = profile.TryGetProperty("sub", out var sb) ? sb.GetString() : null;
            var name = profile.TryGetProperty("name", out var nm) ? nm.GetString() : email;
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(sub))
                throw new HttpStatusException(400, "Google account email not available");
            return (sub, email, name ?? email);
        }

        using var ghTokenReq = new HttpRequestMessage(HttpMethod.Post, "https://github.com/login/oauth/access_token");
        ghTokenReq.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        ghTokenReq.Content = new StringContent(
            JsonSerializer.Serialize(new { client_id = clientId, client_secret = clientSecret, code, redirect_uri = redirectUri }),
            Encoding.UTF8, "application/json");
        using var ghTokenResp = await client.SendAsync(ghTokenReq);
        var ghTokenJson = JsonDocument.Parse(await ghTokenResp.Content.ReadAsStringAsync());
        if (!ghTokenResp.IsSuccessStatusCode || !ghTokenJson.RootElement.TryGetProperty("access_token", out var ghAt))
            throw new HttpStatusException(400, "GitHub token exchange failed");

        var tokenVal = ghAt.GetString()!;
        using var ghUserReq = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user");
        ghUserReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenVal);
        ghUserReq.Headers.UserAgent.ParseAdd("IronPulse-Gym-App");
        using var ghUserResp = await client.SendAsync(ghUserReq);
        var ghProfile = JsonDocument.Parse(await ghUserResp.Content.ReadAsStringAsync()).RootElement;
        var ghId = ghProfile.TryGetProperty("id", out var idEl) ? idEl.GetInt64().ToString() : "";
        var ghEmail = ghProfile.TryGetProperty("email", out var gEm) && gEm.ValueKind == JsonValueKind.String ? gEm.GetString() : "";
        var ghName = ghProfile.TryGetProperty("name", out var gNm) && gNm.ValueKind == JsonValueKind.String
            ? gNm.GetString()
            : (ghProfile.TryGetProperty("login", out var gLg) ? gLg.GetString() : "");

        if (string.IsNullOrEmpty(ghEmail))
        {
            using var emailsReq = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user/emails");
            emailsReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenVal);
            emailsReq.Headers.UserAgent.ParseAdd("IronPulse-Gym-App");
            using var emailsResp = await client.SendAsync(emailsReq);
            var emailsArr = JsonDocument.Parse(await emailsResp.Content.ReadAsStringAsync()).RootElement;
            if (emailsArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in emailsArr.EnumerateArray())
                {
                    if (item.TryGetProperty("email", out var eVal))
                    {
                        ghEmail = eVal.GetString() ?? "";
                        if (item.TryGetProperty("primary", out var pr) && pr.GetBoolean()) break;
                    }
                }
            }
        }
        if (string.IsNullOrEmpty(ghEmail) || string.IsNullOrEmpty(ghId))
            throw new HttpStatusException(400, "GitHub account email not available");
        return (ghId, ghEmail, string.IsNullOrWhiteSpace(ghName) ? ghEmail : ghName);
    }
}
