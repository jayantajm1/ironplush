using IronPulse.Api.Models;
using IronPulse.Api.Repositories;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public class MemberService : IMemberService
{
    private readonly IMemberRepository _memberRepo;
    private readonly IPlanRepository _planRepo;
    private readonly IAttendanceRepository _attendanceRepo;
    private readonly IWhatsAppLogRepository _whatsAppLogRepo;
    private readonly ISettingsService _settings;

    public MemberService(
        IMemberRepository memberRepo,
        IPlanRepository planRepo,
        IAttendanceRepository attendanceRepo,
        IWhatsAppLogRepository whatsAppLogRepo,
        ISettingsService settings)
    {
        _memberRepo = memberRepo;
        _planRepo = planRepo;
        _attendanceRepo = attendanceRepo;
        _whatsAppLogRepo = whatsAppLogRepo;
        _settings = settings;
    }

    public static (int DaysRemaining, string ComputedStatus) ComputeStatus(
        string rawStatus,
        string subscriptionEnd,
        string todayStr,
        int alertDaysBefore)
    {
        var daysRemaining = DateHelper.DiffDays(todayStr, subscriptionEnd);
        if (rawStatus is "paused" or "inactive")
            return (daysRemaining, rawStatus);
        if (daysRemaining < 0)
            return (daysRemaining, "expired");
        if (daysRemaining <= alertDaysBefore)
            return (daysRemaining, "expiring_soon");
        return (daysRemaining, "active");
    }

    public async Task<int> ComputeStreakAsync(int memberId, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        var dates = await _attendanceRepo.GetRecentDatesForMemberAsync(memberId, 90);

        if (dates.Count == 0) return 0;
        var set = new HashSet<string>(dates);
        var cursor = set.Contains(todayStr) ? todayStr : DateHelper.AddDays(todayStr, -1);
        if (!set.Contains(cursor)) return 0;

        var streak = 0;
        while (set.Contains(cursor))
        {
            streak++;
            cursor = DateHelper.AddDays(cursor, -1);
        }
        return streak;
    }

    private EnrichedMemberDto ToEnrichedDto(
        Member m, string todayStr, int alertDaysBefore, bool checkedInToday, int streak)
    {
        var (daysRemaining, computedStatus) = ComputeStatus(m.Status, m.SubscriptionEnd, todayStr, alertDaysBefore);
        return new EnrichedMemberDto
        {
            Id = m.Id,
            MemberCode = m.MemberCode,
            FullName = m.FullName,
            Phone = m.Phone,
            Email = m.Email,
            Gender = m.Gender,
            Goal = m.Goal,
            PlanId = m.PlanId,
            PlanName = m.PlanName,
            PlanDurationDays = m.PlanDurationDays,
            PlanPrice = m.PlanPrice,
            SubscriptionStart = m.SubscriptionStart,
            SubscriptionEnd = m.SubscriptionEnd,
            Status = m.Status,
            WhatsappOptIn = m.WhatsappOptIn,
            Notes = m.Notes,
            DaysRemaining = daysRemaining,
            ComputedStatus = computedStatus,
            CheckedInToday = checkedInToday,
            CurrentStreak = streak,
        };
    }

    public async Task<List<EnrichedMemberDto>> ListMembersAsync(
        string? search = null, string? status = null, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        var cfg = await _settings.GetSettingsAsync();
        var members = await _memberRepo.ListWithPlanAsync();
        var checkedInIds = await _attendanceRepo.GetCheckedInMemberIdsForDateAsync(todayStr);

        var result = new List<EnrichedMemberDto>(members.Count);
        foreach (var m in members)
        {
            var streak = await ComputeStreakAsync(m.Id, todayStr);
            result.Add(ToEnrichedDto(m, todayStr, cfg.RenewalAlertDaysBefore, checkedInIds.Contains(m.Id), streak));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLowerInvariant();
            result = result.Where(m =>
                m.FullName.ToLowerInvariant().Contains(q) ||
                m.Phone.ToLowerInvariant().Contains(q) ||
                m.MemberCode.ToLowerInvariant().Contains(q) ||
                m.Email.ToLowerInvariant().Contains(q)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(status) && status != "all")
        {
            result = result.Where(m => m.ComputedStatus == status).ToList();
        }

        return result;
    }

    public async Task<EnrichedMemberDto?> GetMemberByIdAsync(int id, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        var cfg = await _settings.GetSettingsAsync();
        var m = await _memberRepo.GetWithPlanByIdAsync(id);
        if (m is null) return null;

        var checkedIn = await _attendanceRepo.ExistsForMemberDateAsync(id, todayStr);
        var streak = await ComputeStreakAsync(m.Id, todayStr);
        return ToEnrichedDto(m, todayStr, cfg.RenewalAlertDaysBefore, checkedIn, streak);
    }

    public async Task<object?> GetMemberDetailAsync(int id)
    {
        var member = await GetMemberByIdAsync(id);
        if (member is null) return null;

        var attendanceHistory = await _attendanceRepo.ListByMemberAsync(id, 30);
        var payments = await _memberRepo.ListPaymentsByMemberAsync(id, 20);
        var whatsappLogs = await _whatsAppLogRepo.ListByMemberAsync(id, 20);

        return new { member, attendanceHistory, payments, whatsappLogs };
    }

    public async Task<EnrichedMemberDto> CreateMemberAsync(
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
        string pin = "1234")
    {
        var plan = await _planRepo.GetByIdAsync(planId)
            ?? throw new KeyNotFoundException("Selected membership plan not found");

        var start = string.IsNullOrWhiteSpace(subscriptionStart) ? DateHelper.ToDateString() : subscriptionStart;
        var end = string.IsNullOrWhiteSpace(subscriptionEnd) ? DateHelper.AddDays(start, plan.DurationDays) : subscriptionEnd;
        var maxId = await _memberRepo.GetMaxMemberIdAsync();
        var code = $"GYM-{1001 + maxId}";
        var normalizedPhone = DateHelper.NormalizePhone(phone);
        var now = DateHelper.NowIsoLocal();

        var memberId = await _memberRepo.InsertAsync(
            code,
            fullName.Trim(),
            normalizedPhone,
            email?.Trim() ?? "",
            string.IsNullOrWhiteSpace(gender) ? "other" : gender,
            string.IsNullOrWhiteSpace(goal) ? "General Fitness" : goal.Trim(),
            plan.Id,
            start,
            end,
            "active",
            whatsappOptIn ? 1 : 0,
            notes?.Trim() ?? "",
            BCrypt.Net.BCrypt.HashPassword(pin, 8),
            now);

        await _memberRepo.InsertPaymentAsync(
            memberId,
            plan.Id,
            amountPaid ?? plan.Price,
            string.IsNullOrWhiteSpace(paymentMethod) ? "upi" : paymentMethod,
            start,
            end,
            now,
            "Initial membership enrollment");

        return (await GetMemberByIdAsync(memberId))!;
    }

    public async Task<EnrichedMemberDto?> UpdateMemberAsync(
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
        string? notes = null)
    {
        var existing = await _memberRepo.GetByIdAsync(id);
        if (existing is null) return null;

        await _memberRepo.UpdateAsync(
            id,
            fullName is not null ? fullName.Trim() : existing.FullName,
            phone is not null ? DateHelper.NormalizePhone(phone) : existing.Phone,
            email is not null ? email.Trim() : existing.Email,
            gender ?? existing.Gender,
            goal is not null ? goal.Trim() : existing.Goal,
            planId ?? existing.PlanId,
            subscriptionStart ?? existing.SubscriptionStart,
            subscriptionEnd ?? existing.SubscriptionEnd,
            status ?? existing.Status,
            whatsappOptIn.HasValue ? (whatsappOptIn.Value ? 1 : 0) : existing.WhatsappOptIn,
            notes is not null ? notes.Trim() : existing.Notes,
            DateHelper.NowIsoLocal());

        return await GetMemberByIdAsync(id);
    }

    public async Task<(EnrichedMemberDto Member, string NewStart, string NewEnd, double Amount)> RenewSubscriptionAsync(
        int memberId,
        int? planId = null,
        string? paymentMethod = null,
        double? amount = null,
        string? notes = null,
        string? todayStr = null)
    {
        var existing = await _memberRepo.GetByIdAsync(memberId)
            ?? throw new KeyNotFoundException("Member not found");

        var targetPlanId = planId ?? existing.PlanId
            ?? throw new InvalidOperationException("Plan ID is required to renew subscription");

        var plan = await _planRepo.GetByIdAsync(targetPlanId)
            ?? throw new KeyNotFoundException("Selected plan not found");

        todayStr ??= DateHelper.ToDateString();
        var baseDate = DateHelper.DiffDays(todayStr, existing.SubscriptionEnd) >= 0
            ? DateHelper.AddDays(existing.SubscriptionEnd, 1)
            : todayStr;
        var newStart = baseDate;
        var newEnd = DateHelper.AddDays(newStart, plan.DurationDays);
        var paidAmount = amount ?? plan.Price;
        var now = DateHelper.NowIsoLocal();

        await _memberRepo.UpdateSubscriptionAsync(memberId, plan.Id, newStart, newEnd, now);
        await _memberRepo.InsertPaymentAsync(
            memberId,
            plan.Id,
            paidAmount,
            string.IsNullOrWhiteSpace(paymentMethod) ? "upi" : paymentMethod,
            newStart,
            newEnd,
            now,
            string.IsNullOrWhiteSpace(notes) ? "Subscription renewal" : notes.Trim());

        return ((await GetMemberByIdAsync(memberId, todayStr))!, newStart, newEnd, paidAmount);
    }

    public Task<bool> DeleteMemberAsync(int id)
        => _memberRepo.DeleteByIdAsync(id);
}
