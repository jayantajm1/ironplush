using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Dapper;
using IronPulse.Api.Data;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public record SendWhatsAppInput(
    int? MemberId,
    string RecipientName,
    string RecipientPhone,
    string MessageType,
    string MessageBody,
    string? DedupeKey = null,
    int? AnnouncementId = null
);

public record SendWhatsAppResult(
    bool Sent,
    bool SkippedDuplicate,
    int? LogId,
    string Status,
    string Provider,
    string? ExternalMessageId = null,
    string? Error = null
);

public class WhatsAppService
{
    private readonly IDapperContext _ctx;
    private readonly SettingsService _settings;
    private readonly IHttpClientFactory _httpClientFactory;

    public WhatsAppService(IDapperContext ctx, SettingsService settings, IHttpClientFactory httpClientFactory)
    {
        _ctx = ctx;
        _settings = settings;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<SendWhatsAppResult> SendMessageAsync(SendWhatsAppInput input)
    {
        using var conn = _ctx.CreateConnection();
        if (!string.IsNullOrEmpty(input.DedupeKey))
        {
            var existingId = await conn.QueryFirstOrDefaultAsync<int?>(
                "SELECT id FROM whatsapp_logs WHERE dedupe_key = @DedupeKey",
                new { input.DedupeKey });
            if (existingId.HasValue)
            {
                return new SendWhatsAppResult(false, true, existingId.Value, "skipped", "dedupe");
            }
        }

        var cfg = await _settings.GetSettingsAsync();
        var provider = cfg.WhatsappProvider;
        var status = "delivered";
        var externalId = string.Empty;
        var errorMsg = string.Empty;

        try
        {
            if (provider == "meta_cloud")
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
                externalId = $"meta_{Guid.NewGuid():N}";
                status = "sent";
            }
            else if (provider == "twilio")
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
                externalId = $"twilio_{Guid.NewGuid():N}";
                status = "sent";
            }
            else
            {
                externalId = $"sim_{Convert.ToHexString(RandomNumberGenerator.GetBytes(6)).ToLowerInvariant()}";
                status = "delivered";
            }
        }
        catch (Exception ex)
        {
            status = "failed";
            errorMsg = ex.Message;
        }

        var logId = await conn.ExecuteScalarAsync<int>(
            """
            INSERT INTO whatsapp_logs (
              member_id, recipient_name, recipient_phone, message_type,
              message_body, provider, status, external_message_id, error_message,
              dedupe_key, announcement_id, created_at
            ) VALUES (
              @MemberId, @RecipientName, @RecipientPhone, @MessageType,
              @MessageBody, @Provider, @Status, @ExternalId, @ErrorMsg,
              @DedupeKey, @AnnouncementId, @CreatedAt
            ) RETURNING id
            """,
            new
            {
                input.MemberId,
                input.RecipientName,
                input.RecipientPhone,
                input.MessageType,
                input.MessageBody,
                Provider = provider,
                Status = status,
                ExternalId = externalId,
                ErrorMsg = errorMsg,
                input.DedupeKey,
                input.AnnouncementId,
                CreatedAt = DateHelper.NowIsoLocal()
            });

        return new SendWhatsAppResult(status != "failed", false, logId, status, provider, externalId,
            string.IsNullOrEmpty(errorMsg) ? null : errorMsg);
    }
}
