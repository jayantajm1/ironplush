using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using IronPulse.Api.Models;
using IronPulse.Api.Repositories;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

/// <summary>
/// Strategy interface for polymorphic WhatsApp message delivery channels.
/// </summary>
internal interface IWhatsAppChannelStrategy
{
    string ProviderName { get; }
    Task<(string Status, string ExternalId)> DispatchAsync(SendWhatsAppInput input, GymSettingsDto cfg);
}

internal sealed class SimulatorWhatsAppStrategy : IWhatsAppChannelStrategy
{
    public string ProviderName => "simulator";

    public Task<(string Status, string ExternalId)> DispatchAsync(SendWhatsAppInput input, GymSettingsDto cfg)
    {
        var externalId = $"sim_{Convert.ToHexString(RandomNumberGenerator.GetBytes(6)).ToLowerInvariant()}";
        return Task.FromResult(("delivered", externalId));
    }
}

internal sealed class MetaCloudWhatsAppStrategy : IWhatsAppChannelStrategy
{
    private readonly IHttpClientFactory _httpClientFactory;

    public MetaCloudWhatsAppStrategy(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public string ProviderName => "meta_cloud";

    public async Task<(string Status, string ExternalId)> DispatchAsync(SendWhatsAppInput input, GymSettingsDto cfg)
    {
        if (string.IsNullOrWhiteSpace(cfg.WhatsappAccessToken) || string.IsNullOrWhiteSpace(cfg.WhatsappPhoneNumberId))
            throw new InvalidOperationException("Meta WhatsApp Cloud API credentials are not configured");

        var toDigits = Regex.Replace(input.RecipientPhone, @"[^\d]", "");
        var url = $"https://graph.facebook.com/v21.0/{Uri.EscapeDataString(cfg.WhatsappPhoneNumberId)}/messages";
        var client = _httpClientFactory.CreateClient();
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cfg.WhatsappAccessToken);
        req.Content = new StringContent(
            JsonSerializer.Serialize(new
            {
                messaging_product = "whatsapp",
                recipient_type = "individual",
                to = toDigits,
                type = "text",
                text = new { preview_url = false, body = input.MessageBody }
            }),
            Encoding.UTF8,
            "application/json");
        using var resp = await client.SendAsync(req);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"Meta API HTTP {(int)resp.StatusCode}");

        return ("sent", $"meta_{Guid.NewGuid():N}");
    }
}

internal sealed class TwilioWhatsAppStrategy : IWhatsAppChannelStrategy
{
    private readonly IHttpClientFactory _httpClientFactory;

    public TwilioWhatsAppStrategy(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public string ProviderName => "twilio";

    public async Task<(string Status, string ExternalId)> DispatchAsync(SendWhatsAppInput input, GymSettingsDto cfg)
    {
        if (string.IsNullOrWhiteSpace(cfg.TwilioAccountSid) ||
            string.IsNullOrWhiteSpace(cfg.TwilioAuthToken) ||
            string.IsNullOrWhiteSpace(cfg.TwilioWhatsappFrom))
            throw new InvalidOperationException("Twilio WhatsApp credentials are not configured");

        var url = $"https://api.twilio.com/2010-04-01/Accounts/{Uri.EscapeDataString(cfg.TwilioAccountSid)}/Messages.json";
        var client = _httpClientFactory.CreateClient();
        var authBytes = Encoding.ASCII.GetBytes($"{cfg.TwilioAccountSid}:{cfg.TwilioAuthToken}");
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(authBytes));
        var fromVal = cfg.TwilioWhatsappFrom.StartsWith("whatsapp:") ? cfg.TwilioWhatsappFrom : $"whatsapp:{cfg.TwilioWhatsappFrom}";
        var toVal = input.RecipientPhone.StartsWith("whatsapp:") ? input.RecipientPhone : $"whatsapp:{input.RecipientPhone}";
        req.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["From"] = fromVal,
            ["To"] = toVal,
            ["Body"] = input.MessageBody
        });
        using var resp = await client.SendAsync(req);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"Twilio HTTP {(int)resp.StatusCode}");

        return ("sent", $"twilio_{Guid.NewGuid():N}");
    }
}

public class WhatsAppService : IWhatsAppService
{
    private readonly IWhatsAppLogRepository _logRepo;
    private readonly ISettingsService _settings;
    private readonly IReadOnlyDictionary<string, IWhatsAppChannelStrategy> _strategies;

    public WhatsAppService(
        IWhatsAppLogRepository logRepo,
        ISettingsService settings,
        IHttpClientFactory httpClientFactory)
    {
        _logRepo = logRepo;
        _settings = settings;
        _strategies = new Dictionary<string, IWhatsAppChannelStrategy>
        {
            ["simulator"] = new SimulatorWhatsAppStrategy(),
            ["meta_cloud"] = new MetaCloudWhatsAppStrategy(httpClientFactory),
            ["twilio"] = new TwilioWhatsAppStrategy(httpClientFactory)
        };
    }

    public async Task<SendWhatsAppResult> SendMessageAsync(SendWhatsAppInput input)
    {
        if (!string.IsNullOrEmpty(input.DedupeKey))
        {
            var existingId = await _logRepo.FindIdByDedupeKeyAsync(input.DedupeKey);
            if (existingId.HasValue)
            {
                return new SendWhatsAppResult(false, true, existingId.Value, "skipped", "dedupe");
            }
        }

        var cfg = await _settings.GetSettingsAsync();
        var strategy = _strategies.GetValueOrDefault(cfg.WhatsappProvider, _strategies["simulator"]);
        var status = "delivered";
        var externalId = string.Empty;
        var errorMsg = string.Empty;

        try
        {
            (status, externalId) = await strategy.DispatchAsync(input, cfg);
        }
        catch (Exception ex)
        {
            status = "failed";
            errorMsg = ex.Message;
        }

        var logId = await _logRepo.InsertAsync(
            input.MemberId,
            input.RecipientName,
            input.RecipientPhone,
            input.MessageType,
            input.MessageBody,
            strategy.ProviderName,
            status,
            externalId,
            errorMsg,
            input.DedupeKey,
            input.AnnouncementId,
            DateHelper.NowIsoLocal());

        return new SendWhatsAppResult(
            status != "failed",
            false,
            logId,
            status,
            strategy.ProviderName,
            externalId,
            string.IsNullOrEmpty(errorMsg) ? null : errorMsg);
    }
}
