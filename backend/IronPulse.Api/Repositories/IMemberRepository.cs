using System.Text.Json.Serialization;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class MemberPaymentView
{
    public int Id { get; set; }
    public double Amount { get; set; }
    [JsonPropertyName("payment_method")] public string PaymentMethod { get; set; } = string.Empty;
    [JsonPropertyName("period_start")] public string PeriodStart { get; set; } = string.Empty;
    [JsonPropertyName("period_end")] public string PeriodEnd { get; set; } = string.Empty;
    [JsonPropertyName("paid_at")] public string PaidAt { get; set; } = string.Empty;
    [JsonPropertyName("plan_name")] public string? PlanName { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public interface IMemberRepository : IBaseRepository<Member>
{
    Task<List<Member>> ListWithPlanAsync();
    Task<Member?> GetWithPlanByIdAsync(int id);
    Task<Member?> FindByIdentifierAsync(string trimmed, string normalizedPhone);
    Task<int?> FindIdByCodeOrPhoneAsync(string codeOrPhone);
    Task<Member?> FindByOAuthOrEmailAsync(string provider, string subject, string email);
    Task<bool> ExistsByPhoneAsync(string phone);
    Task<bool> ExistsByEmailAsync(string email);
    Task<int> GetMaxMemberIdAsync();
    Task<int> InsertAsync(
        string memberCode,
        string fullName,
        string phone,
        string email,
        string gender,
        string goal,
        int? planId,
        string subscriptionStart,
        string subscriptionEnd,
        string status,
        int whatsappOptIn,
        string notes,
        string pinHash,
        string now);
    Task UpdateAsync(
        int id,
        string fullName,
        string phone,
        string email,
        string gender,
        string goal,
        int? planId,
        string subscriptionStart,
        string subscriptionEnd,
        string status,
        int whatsappOptIn,
        string notes,
        string now);
    Task UpdateSubscriptionAsync(
        int id,
        int planId,
        string newStart,
        string newEnd,
        string now);
    Task UpdatePinAsync(int id, string pinHash, string now);
    Task UpdateWeeklyGoalAsync(
        int id,
        int weeklyWorkoutTarget,
        string weeklyGoalNote,
        double? currentWeightKg,
        double? targetWeightKg,
        string now);
    Task UpdateCurrentWeightAsync(int id, double weightKg);
    Task UpdateOAuthAsync(int id, string provider, string subject);
    Task InsertPaymentAsync(
        int memberId,
        int? planId,
        double amount,
        string paymentMethod,
        string periodStart,
        string periodEnd,
        string paidAt,
        string notes);
    Task<List<MemberPaymentView>> ListPaymentsByMemberAsync(int memberId, int limit = 20);
    Task<double> GetMonthlyRevenueAsync(string monthPrefix);
}
