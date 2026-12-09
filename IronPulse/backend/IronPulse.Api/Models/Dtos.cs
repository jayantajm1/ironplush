using System.Text.Json.Serialization;

namespace IronPulse.Api.Models;

public record AuthUserDto(
    int Id,
    string Email,
    string Name,
    string Role,
    int? MemberId = null,
    string? MemberCode = null
);

public class EnrichedMemberDto
{
    public int Id { get; set; }
    [JsonPropertyName("member_code")] public string MemberCode { get; set; } = string.Empty;
    [JsonPropertyName("full_name")] public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Gender { get; set; } = "other";
    public string Goal { get; set; } = string.Empty;
    [JsonPropertyName("plan_id")] public int? PlanId { get; set; }
    [JsonPropertyName("plan_name")] public string? PlanName { get; set; }
    [JsonPropertyName("plan_duration_days")] public int? PlanDurationDays { get; set; }
    [JsonPropertyName("plan_price")] public double? PlanPrice { get; set; }
    [JsonPropertyName("subscription_start")] public string SubscriptionStart { get; set; } = string.Empty;
    [JsonPropertyName("subscription_end")] public string SubscriptionEnd { get; set; } = string.Empty;
    public string Status { get; set; } = "active";
    [JsonPropertyName("whatsapp_opt_in")] public int WhatsappOptIn { get; set; } = 1;
    public string Notes { get; set; } = string.Empty;
    [JsonPropertyName("days_remaining")] public int DaysRemaining { get; set; }
    [JsonPropertyName("computed_status")] public string ComputedStatus { get; set; } = "active";
    [JsonPropertyName("checked_in_today")] public bool CheckedInToday { get; set; }
    [JsonPropertyName("current_streak")] public int CurrentStreak { get; set; }
}

public class RenewalCandidateDto : EnrichedMemberDto
{
    [JsonPropertyName("preview_message")] public string PreviewMessage { get; set; } = string.Empty;
    [JsonPropertyName("already_sent_today")] public bool AlreadySentToday { get; set; }
}

public class GymSettingsDto
{
    [JsonPropertyName("gym_name")] public string GymName { get; set; } = "IronPulse Fitness";
    [JsonPropertyName("currency_symbol")] public string CurrencySymbol { get; set; } = "₹";
    [JsonPropertyName("daily_greeting_enabled")] public bool DailyGreetingEnabled { get; set; } = true;
    [JsonPropertyName("daily_greeting_time")] public string DailyGreetingTime { get; set; } = "07:00";
    [JsonPropertyName("renewal_alert_enabled")] public bool RenewalAlertEnabled { get; set; } = true;
    [JsonPropertyName("renewal_alert_days_before")] public int RenewalAlertDaysBefore { get; set; } = 4;
    [JsonPropertyName("renewal_alert_time")] public string RenewalAlertTime { get; set; } = "09:00";
    [JsonPropertyName("announcement_scheduler_enabled")] public bool AnnouncementSchedulerEnabled { get; set; } = true;
    [JsonPropertyName("whatsapp_provider")] public string WhatsappProvider { get; set; } = "simulator";
    [JsonPropertyName("whatsapp_phone_number_id")] public string WhatsappPhoneNumberId { get; set; } = string.Empty;
    [JsonPropertyName("whatsapp_access_token")] public string WhatsappAccessToken { get; set; } = string.Empty;
    [JsonPropertyName("twilio_account_sid")] public string TwilioAccountSid { get; set; } = string.Empty;
    [JsonPropertyName("twilio_auth_token")] public string TwilioAuthToken { get; set; } = string.Empty;
    [JsonPropertyName("twilio_whatsapp_from")] public string TwilioWhatsappFrom { get; set; } = string.Empty;
    [JsonPropertyName("google_client_id")] public string GoogleClientId { get; set; } = string.Empty;
    [JsonPropertyName("google_client_secret")] public string GoogleClientSecret { get; set; } = string.Empty;
    [JsonPropertyName("github_client_id")] public string GithubClientId { get; set; } = string.Empty;
    [JsonPropertyName("github_client_secret")] public string GithubClientSecret { get; set; } = string.Empty;
}

public record GreetingPayload(string Title, string Category, string Message);

public record JobRunSummary(int TotalEligible, int Sent, int SkippedDuplicate, int Failed);
