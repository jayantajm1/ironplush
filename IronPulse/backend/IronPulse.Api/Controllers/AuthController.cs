using System.Security.Claims;
using System.Text.Json.Serialization;
using Dapper;
using IronPulse.Api.Data;
using IronPulse.Api.Models;
using IronPulse.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IronPulse.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IDapperContext _ctx;
    private readonly AuthService _auth;
    private readonly MemberPortalService _portal;

    public AuthController(IDapperContext ctx, AuthService auth, MemberPortalService portal)
    {
        _ctx = ctx;
        _auth = auth;
        _portal = portal;
    }

    public record StaffLoginRequest(string Email, string Password);
    public record MemberLoginRequest(string Identifier, string Pin);
    public record RegisterRequest(
        string AccountType,
        [property: JsonPropertyName("full_name")] string? FullName,
        string? Name,
        string? Phone,
        string? Email,
        string? Pin,
        string? Password,
        string? Goal,
        [property: JsonPropertyName("plan_id")] int? PlanId,
        [property: JsonPropertyName("whatsapp_opt_in")] bool? WhatsappOptIn);
    public record OAuthSandboxRequest(string Provider, string Role, string Email, string Name);

    [HttpPost("login")]
    public async Task<IActionResult> StaffLogin([FromBody] StaffLoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(new { error = "Valid email and password are required" });

        var email = req.Email.Trim().ToLowerInvariant();
        using var conn = _ctx.CreateConnection();
        var user = await conn.QueryFirstOrDefaultAsync<User>(
            "SELECT * FROM users WHERE LOWER(email) = @Email",
            new { Email = email });

        if (user is null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { error = "Invalid email or password" });

        var dto = new AuthUserDto(user.Id, user.Email, user.Name, user.Role);
        return Ok(new { token = _auth.SignToken(dto), user = dto });
    }

    [HttpPost("member-login")]
    public async Task<IActionResult> MemberLogin([FromBody] MemberLoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Identifier) || string.IsNullOrWhiteSpace(req.Pin))
            return BadRequest(new { error = "Member code or phone and PIN are required" });

        var member = await _portal.AuthenticateMemberAsync(req.Identifier, req.Pin);
        if (member is null)
            return Unauthorized(new { error = "Invalid member code/phone or PIN" });

        var email = string.IsNullOrEmpty(member.Email) ? $"{member.MemberCode.ToLowerInvariant()}@member.ironpulse.fit" : member.Email;
        var dto = new AuthUserDto(member.Id, email, member.FullName, "member", member.Id, member.MemberCode);
        return Ok(new { token = _auth.SignToken(dto), user = dto });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        if (req.AccountType == "member")
        {
            if (string.IsNullOrWhiteSpace(req.FullName) || req.FullName.Trim().Length < 2 ||
                string.IsNullOrWhiteSpace(req.Phone) || req.Phone.Trim().Length < 7 ||
                string.IsNullOrWhiteSpace(req.Pin) || req.Pin.Length < 4)
                return BadRequest(new { error = "Full name, valid phone, and 4+ char PIN are required" });

            var (token, user) = await _auth.RegisterMemberAsync(
                req.FullName, req.Phone, req.Pin, req.Email, req.Goal, req.PlanId, req.WhatsappOptIn ?? true);
            return StatusCode(201, new { token, user });
        }

        if (req.AccountType == "staff")
        {
            if (string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.Email) ||
                string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 6)
                return BadRequest(new { error = "Name, valid email, and 6+ char password are required" });

            var (token, user) = await _auth.RegisterStaffAsync(req.Name, req.Email, req.Password);
            return StatusCode(201, new { token, user });
        }

        return BadRequest(new { error = "accountType must be member or staff" });
    }

    [HttpGet("oauth/providers")]
    public async Task<IActionResult> OAuthProviders()
    {
        var cfg = await _auth.GetOAuthConfigAsync();
        return Ok(new
        {
            google = new { configured = cfg.GoogleConfigured },
            github = new { configured = cfg.GithubConfigured }
        });
    }

    [HttpPost("oauth/sandbox")]
    public async Task<IActionResult> OAuthSandbox([FromBody] OAuthSandboxRequest req)
    {
        if (req.Provider is not ("google" or "github") ||
            string.IsNullOrWhiteSpace(req.Email) ||
            string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { error = "Valid provider, name, and email are required" });

        var role = req.Role == "staff" ? "staff" : "member";
        var (token, user) = await _auth.FindOrProvisionOAuthUserAsync(
            req.Provider, $"sandbox_{req.Email.ToLowerInvariant()}", role, req.Email, req.Name);
        return Ok(new { token, user });
    }

    [HttpGet("oauth/{provider}")]
    public async Task<IActionResult> StartOAuth(string provider, [FromQuery] string? role = "member", [FromQuery] string? origin = null)
    {
        if (provider is not ("google" or "github"))
            return NotFound(new { error = "Unsupported OAuth2 provider" });

        var baseOrigin = $"{Request.Scheme}://{Request.Host}";
        var redirectOrigin = !string.IsNullOrWhiteSpace(origin) && origin.StartsWith("http") ? origin : baseOrigin;
        var cfg = await _auth.GetOAuthConfigAsync();
        var isConfigured = provider == "google" ? cfg.GoogleConfigured : cfg.GithubConfigured;
        if (!isConfigured)
            return Redirect($"{redirectOrigin}/#oauth_error={Uri.EscapeDataString($"{provider} OAuth2 credentials are not configured yet")}");

        var redirectUri = $"{baseOrigin}/api/auth/oauth/{provider}/callback";
        var state = _auth.SignOAuthState(provider, role == "staff" ? "staff" : "member", redirectOrigin);

        if (provider == "google")
        {
            var url = $"https://accounts.google.com/o/oauth2/v2/auth?client_id={Uri.EscapeDataString(cfg.GoogleId)}&redirect_uri={Uri.EscapeDataString(redirectUri)}&response_type=code&scope={Uri.EscapeDataString("openid email profile")}&state={Uri.EscapeDataString(state)}&prompt=select_account";
            return Redirect(url);
        }

        var ghUrl = $"https://github.com/login/oauth/authorize?client_id={Uri.EscapeDataString(cfg.GithubId)}&redirect_uri={Uri.EscapeDataString(redirectUri)}&scope={Uri.EscapeDataString("read:user user:email")}&state={Uri.EscapeDataString(state)}";
        return Redirect(ghUrl);
    }

    [HttpGet("oauth/{provider}/callback")]
    public async Task<IActionResult> OAuthCallback(string provider, [FromQuery] string? code, [FromQuery] string? state)
    {
        var baseOrigin = $"{Request.Scheme}://{Request.Host}";
        if (string.IsNullOrWhiteSpace(state))
            return Redirect($"{baseOrigin}/#oauth_error={Uri.EscapeDataString("Invalid OAuth2 state")}");

        string stProvider, stRole, stOrigin;
        try
        {
            (stProvider, stRole, stOrigin) = _auth.VerifyOAuthState(state);
        }
        catch
        {
            return Redirect($"{baseOrigin}/#oauth_error={Uri.EscapeDataString("Invalid OAuth2 state")}");
        }

        if (string.IsNullOrWhiteSpace(code) || stProvider != provider)
            return Redirect($"{stOrigin}/#oauth_error={Uri.EscapeDataString("OAuth2 authorization cancelled or failed")}");

        try
        {
            var cfg = await _auth.GetOAuthConfigAsync();
            var redirectUri = $"{baseOrigin}/api/auth/oauth/{provider}/callback";
            var clientId = provider == "google" ? cfg.GoogleId : cfg.GithubId;
            var clientSecret = provider == "google" ? cfg.GoogleSecret : cfg.GithubSecret;
            var (subject, email, name) = await _auth.ExchangeOAuthCodeAsync(provider, code, redirectUri, clientId, clientSecret);
            var (token, _) = await _auth.FindOrProvisionOAuthUserAsync(provider, subject, stRole, email, name);
            return Redirect($"{stOrigin}/#oauth_token={Uri.EscapeDataString(token)}");
        }
        catch (Exception ex)
        {
            return Redirect($"{stOrigin}/#oauth_error={Uri.EscapeDataString(ex.Message)}");
        }
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        var email = User.FindFirstValue(ClaimTypes.Email) ?? "";
        var name = User.FindFirstValue(ClaimTypes.Name) ?? "";
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "member";
        int? memberId = int.TryParse(User.FindFirstValue("memberId"), out var mid) ? mid : null;
        var memberCode = User.FindFirstValue("memberCode");
        return Ok(new { user = new AuthUserDto(id, email, name, role, memberId, memberCode) });
    }
}
