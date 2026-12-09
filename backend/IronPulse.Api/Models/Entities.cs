using System.Text.Json.Serialization;

namespace IronPulse.Api.Models;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    [JsonIgnore] public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "admin";
    [JsonPropertyName("oauth_provider")] public string OAuthProvider { get; set; } = string.Empty;
    [JsonPropertyName("oauth_subject")] public string OAuthSubject { get; set; } = string.Empty;
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
}

public class Plan
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    [JsonPropertyName("duration_days")] public int DurationDays { get; set; }
    public double Price { get; set; }
    public string Description { get; set; } = string.Empty;
    [JsonPropertyName("is_active")] public int IsActive { get; set; } = 1;
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
}

public class Member
{
    public int Id { get; set; }
    [JsonPropertyName("member_code")] public string MemberCode { get; set; } = string.Empty;
    [JsonPropertyName("full_name")] public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Gender { get; set; } = "other";
    public string Goal { get; set; } = "General Fitness";
    [JsonPropertyName("plan_id")] public int? PlanId { get; set; }
    [JsonPropertyName("plan_name")] public string? PlanName { get; set; }
    [JsonPropertyName("plan_duration_days")] public int? PlanDurationDays { get; set; }
    [JsonPropertyName("plan_price")] public double? PlanPrice { get; set; }
    [JsonPropertyName("subscription_start")] public string SubscriptionStart { get; set; } = string.Empty;
    [JsonPropertyName("subscription_end")] public string SubscriptionEnd { get; set; } = string.Empty;
    public string Status { get; set; } = "active";
    [JsonPropertyName("whatsapp_opt_in")] public int WhatsappOptIn { get; set; } = 1;
    public string Notes { get; set; } = string.Empty;
    [JsonIgnore] public string PinHash { get; set; } = string.Empty;
    [JsonPropertyName("weekly_workout_target")] public int WeeklyWorkoutTarget { get; set; } = 5;
    [JsonPropertyName("weekly_goal_note")] public string WeeklyGoalNote { get; set; } = "Train consistently 5 days this week";
    [JsonPropertyName("current_weight_kg")] public double? CurrentWeightKg { get; set; }
    [JsonPropertyName("target_weight_kg")] public double? TargetWeightKg { get; set; }
    [JsonPropertyName("oauth_provider")] public string OAuthProvider { get; set; } = string.Empty;
    [JsonPropertyName("oauth_subject")] public string OAuthSubject { get; set; } = string.Empty;
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
    [JsonPropertyName("updated_at")] public string UpdatedAt { get; set; } = string.Empty;
}

public class Payment
{
    public int Id { get; set; }
    [JsonPropertyName("member_id")] public int MemberId { get; set; }
    [JsonPropertyName("plan_id")] public int? PlanId { get; set; }
    public double Amount { get; set; }
    [JsonPropertyName("payment_method")] public string PaymentMethod { get; set; } = "upi";
    [JsonPropertyName("period_start")] public string PeriodStart { get; set; } = string.Empty;
    [JsonPropertyName("period_end")] public string PeriodEnd { get; set; } = string.Empty;
    [JsonPropertyName("paid_at")] public string PaidAt { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
}

public class Attendance
{
    public int Id { get; set; }
    [JsonPropertyName("member_id")] public int MemberId { get; set; }
    [JsonPropertyName("attendance_date")] public string AttendanceDate { get; set; } = string.Empty;
    [JsonPropertyName("check_in_time")] public string CheckInTime { get; set; } = string.Empty;
    [JsonPropertyName("check_out_time")] public string? CheckOutTime { get; set; }
    public string Source { get; set; } = "mobile";
    [JsonPropertyName("greeting_shown")] public string GreetingShown { get; set; } = string.Empty;
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
}

public class MotivationTemplate
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = "morning";
    [JsonPropertyName("message_template")] public string MessageTemplate { get; set; } = string.Empty;
    [JsonPropertyName("is_active")] public int IsActive { get; set; } = 1;
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
}

public class Announcement
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Audience { get; set; } = "all";
    public string Channel { get; set; } = "whatsapp";
    public string Status { get; set; } = "draft";
    [JsonPropertyName("scheduled_at")] public string? ScheduledAt { get; set; }
    [JsonPropertyName("sent_at")] public string? SentAt { get; set; }
    [JsonPropertyName("total_recipients")] public int TotalRecipients { get; set; }
    [JsonPropertyName("sent_count")] public int SentCount { get; set; }
    [JsonPropertyName("failed_count")] public int FailedCount { get; set; }
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
}

public class WhatsAppLog
{
    public int Id { get; set; }
    [JsonPropertyName("member_id")] public int? MemberId { get; set; }
    [JsonPropertyName("recipient_name")] public string RecipientName { get; set; } = string.Empty;
    [JsonPropertyName("recipient_phone")] public string RecipientPhone { get; set; } = string.Empty;
    [JsonPropertyName("message_type")] public string MessageType { get; set; } = string.Empty;
    [JsonPropertyName("message_body")] public string MessageBody { get; set; } = string.Empty;
    public string Provider { get; set; } = "simulator";
    public string Status { get; set; } = "sent";
    [JsonPropertyName("external_message_id")] public string ExternalMessageId { get; set; } = string.Empty;
    [JsonPropertyName("error_message")] public string ErrorMessage { get; set; } = string.Empty;
    [JsonPropertyName("dedupe_key")] public string? DedupeKey { get; set; }
    [JsonPropertyName("announcement_id")] public int? AnnouncementId { get; set; }
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
}

public class GymSetting
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    [JsonPropertyName("updated_at")] public string UpdatedAt { get; set; } = string.Empty;
}

public class WorkoutPlanItem
{
    public int Id { get; set; }
    [JsonPropertyName("member_id")] public int? MemberId { get; set; }
    [JsonPropertyName("day_label")] public string DayLabel { get; set; } = "Daily";
    [JsonPropertyName("focus_title")] public string FocusTitle { get; set; } = string.Empty;
    [JsonPropertyName("exercise_name")] public string ExerciseName { get; set; } = string.Empty;
    [JsonPropertyName("sets_reps")] public string SetsReps { get; set; } = string.Empty;
    [JsonPropertyName("rest_seconds")] public int RestSeconds { get; set; } = 60;
    public string Notes { get; set; } = string.Empty;
    [JsonPropertyName("sort_order")] public int SortOrder { get; set; }
}

public class MealPlanItem
{
    public int Id { get; set; }
    [JsonPropertyName("member_id")] public int? MemberId { get; set; }
    [JsonPropertyName("meal_slot")] public string MealSlot { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    [JsonPropertyName("items_description")] public string ItemsDescription { get; set; } = string.Empty;
    public int Calories { get; set; }
    [JsonPropertyName("protein_g")] public int ProteinG { get; set; }
    [JsonPropertyName("carbs_g")] public int CarbsG { get; set; }
    [JsonPropertyName("fats_g")] public int FatsG { get; set; }
    [JsonPropertyName("sort_order")] public int SortOrder { get; set; }
}

public class CommunityMessage
{
    public int Id { get; set; }
    [JsonPropertyName("member_id")] public int? MemberId { get; set; }
    [JsonPropertyName("author_name")] public string AuthorName { get; set; } = string.Empty;
    [JsonPropertyName("author_role")] public string AuthorRole { get; set; } = "member";
    [JsonPropertyName("author_badge")] public string AuthorBadge { get; set; } = string.Empty;
    public string Category { get; set; } = "general";
    public string Message { get; set; } = string.Empty;
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
}

public class MemberQuery
{
    public int Id { get; set; }
    [JsonPropertyName("member_id")] public int MemberId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Category { get; set; } = "training";
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = "open";
    [JsonPropertyName("admin_reply")] public string AdminReply { get; set; } = string.Empty;
    [JsonPropertyName("replied_at")] public string? RepliedAt { get; set; }
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
}

public class MemberProgressLog
{
    public int Id { get; set; }
    [JsonPropertyName("member_id")] public int MemberId { get; set; }
    [JsonPropertyName("log_date")] public string LogDate { get; set; } = string.Empty;
    [JsonPropertyName("weight_kg")] public double? WeightKg { get; set; }
    [JsonPropertyName("water_liters")] public double? WaterLiters { get; set; }
    public string Notes { get; set; } = string.Empty;
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
}

public class WorkoutLog
{
    public int Id { get; set; }
    [JsonPropertyName("member_id")] public int MemberId { get; set; }
    [JsonPropertyName("log_date")] public string LogDate { get; set; } = string.Empty;
    [JsonPropertyName("exercise_name")] public string ExerciseName { get; set; } = string.Empty;
    public string Category { get; set; } = "strength";
    [JsonPropertyName("sets_reps")] public string SetsReps { get; set; } = string.Empty;
    [JsonPropertyName("weight_kg")] public double? WeightKg { get; set; }
    [JsonPropertyName("duration_minutes")] public int? DurationMinutes { get; set; }
    [JsonPropertyName("calories_burned")] public int? CaloriesBurned { get; set; }
    public string Notes { get; set; } = string.Empty;
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
}

public class DietLog
{
    public int Id { get; set; }
    [JsonPropertyName("member_id")] public int MemberId { get; set; }
    [JsonPropertyName("log_date")] public string LogDate { get; set; } = string.Empty;
    [JsonPropertyName("meal_slot")] public string MealSlot { get; set; } = "Snack";
    [JsonPropertyName("food_name")] public string FoodName { get; set; } = string.Empty;
    public int Calories { get; set; }
    [JsonPropertyName("protein_g")] public int ProteinG { get; set; }
    [JsonPropertyName("carbs_g")] public int CarbsG { get; set; }
    [JsonPropertyName("fats_g")] public int FatsG { get; set; }
    public string Notes { get; set; } = string.Empty;
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
}
