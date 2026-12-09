using IronPulse.Api.Models;
using IronPulse.Api.Repositories;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public class SettingsService : ISettingsService
{
    public static readonly IReadOnlyDictionary<string, string> DefaultSettings = new Dictionary<string, string>
    {
        ["gym_name"] = "IronPulse Fitness",
        ["currency_symbol"] = "₹",
        ["daily_greeting_enabled"] = "true",
        ["daily_greeting_time"] = "07:00",
        ["renewal_alert_enabled"] = "true",
        ["renewal_alert_days_before"] = "4",
        ["renewal_alert_time"] = "09:00",
        ["announcement_scheduler_enabled"] = "true",
        ["whatsapp_provider"] = "simulator",
        ["whatsapp_phone_number_id"] = "",
        ["whatsapp_access_token"] = "",
        ["twilio_account_sid"] = "",
        ["twilio_auth_token"] = "",
        ["twilio_whatsapp_from"] = "",
        ["google_client_id"] = "",
        ["google_client_secret"] = "",
        ["github_client_id"] = "",
        ["github_client_secret"] = "",
    };

    private readonly ISettingsRepository _settingsRepo;

    public SettingsService(ISettingsRepository settingsRepo)
    {
        _settingsRepo = settingsRepo;
    }

    public async Task<GymSettingsDto> GetSettingsAsync()
    {
        var rows = await _settingsRepo.GetAllAsync();
        var map = new Dictionary<string, string>(DefaultSettings);
        foreach (var r in rows)
            map[r.Key] = r.Value;

        var provider = map.GetValueOrDefault("whatsapp_provider", "simulator");
        if (provider != "meta_cloud" && provider != "twilio")
            provider = "simulator";

        var days = int.TryParse(map.GetValueOrDefault("renewal_alert_days_before", "4"), out var d) && d >= 0 ? d : 4;

        return new GymSettingsDto
        {
            GymName = string.IsNullOrWhiteSpace(map.GetValueOrDefault("gym_name")) ? DefaultSettings["gym_name"] : map["gym_name"],
            CurrencySymbol = string.IsNullOrWhiteSpace(map.GetValueOrDefault("currency_symbol")) ? "₹" : map["currency_symbol"],
            DailyGreetingEnabled = map.GetValueOrDefault("daily_greeting_enabled", "true") != "false",
            DailyGreetingTime = string.IsNullOrWhiteSpace(map.GetValueOrDefault("daily_greeting_time")) ? "07:00" : map["daily_greeting_time"],
            RenewalAlertEnabled = map.GetValueOrDefault("renewal_alert_enabled", "true") != "false",
            RenewalAlertDaysBefore = days,
            RenewalAlertTime = string.IsNullOrWhiteSpace(map.GetValueOrDefault("renewal_alert_time")) ? "09:00" : map["renewal_alert_time"],
            AnnouncementSchedulerEnabled = map.GetValueOrDefault("announcement_scheduler_enabled", "true") != "false",
            WhatsappProvider = provider,
            WhatsappPhoneNumberId = map.GetValueOrDefault("whatsapp_phone_number_id", ""),
            WhatsappAccessToken = map.GetValueOrDefault("whatsapp_access_token", ""),
            TwilioAccountSid = map.GetValueOrDefault("twilio_account_sid", ""),
            TwilioAuthToken = map.GetValueOrDefault("twilio_auth_token", ""),
            TwilioWhatsappFrom = map.GetValueOrDefault("twilio_whatsapp_from", ""),
            GoogleClientId = map.GetValueOrDefault("google_client_id", ""),
            GoogleClientSecret = map.GetValueOrDefault("google_client_secret", ""),
            GithubClientId = map.GetValueOrDefault("github_client_id", ""),
            GithubClientSecret = map.GetValueOrDefault("github_client_secret", ""),
        };
    }

    public async Task<GymSettingsDto> UpdateSettingsAsync(Dictionary<string, string?> updates)
    {
        var now = DateHelper.NowIsoLocal();
        foreach (var (key, val) in updates)
        {
            if (val is null || !DefaultSettings.ContainsKey(key)) continue;
            await _settingsRepo.UpsertAsync(key, val, now);
        }
        return await GetSettingsAsync();
    }
}
