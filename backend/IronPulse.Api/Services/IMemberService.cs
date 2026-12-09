using IronPulse.Api.Models;

namespace IronPulse.Api.Services;

public interface IMemberService
{
    Task<int> ComputeStreakAsync(int memberId, string? todayStr = null);
    Task<List<EnrichedMemberDto>> ListMembersAsync(string? search = null, string? status = null, string? todayStr = null);
    Task<EnrichedMemberDto?> GetMemberByIdAsync(int id, string? todayStr = null);
    Task<object?> GetMemberDetailAsync(int id);
    Task<EnrichedMemberDto> CreateMemberAsync(
        string fullName,
        string phone,
        int planId,
        string? email = null,
        string? gender = null,
        string? goal = null,
        string? subscriptionStart = null,
        string? subscriptionEnd = null,
        string? paymentMethod = null,
        double? amountPaid = null,
        bool whatsappOptIn = true,
        string? notes = null,
        string pin = "1234");
    Task<EnrichedMemberDto?> UpdateMemberAsync(
        int id,
        string? fullName = null,
        string? phone = null,
        string? email = null,
        string? gender = null,
        string? goal = null,
        int? planId = null,
        string? subscriptionStart = null,
        string? subscriptionEnd = null,
        string? status = null,
        bool? whatsappOptIn = null,
        string? notes = null);
    Task<(EnrichedMemberDto Member, string NewStart, string NewEnd, double Amount)> RenewSubscriptionAsync(
        int memberId,
        int? planId = null,
        string? paymentMethod = null,
        double? amount = null,
        string? notes = null,
        string? todayStr = null);
    Task<bool> DeleteMemberAsync(int id);
}
