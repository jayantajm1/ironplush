using Dapper;
using IronPulse.Api.Data;
using IronPulse.Api.Models;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public class MemberService
{
    private readonly IDapperContext _ctx;
    private readonly SettingsService _settings;

    public MemberService(IDapperContext ctx, SettingsService settings)
    {
        _ctx = ctx;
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
        using var conn = _ctx.CreateConnection();
        var dates = (await conn.QueryAsync<string>(
            "SELECT attendance_date FROM attendance WHERE member_id = @MemberId ORDER BY attendance_date DESC LIMIT 90",
            new { MemberId = memberId })).ToList();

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

    public async Task<List<EnrichedMemberDto>> ListMembersAsync(string? search = null, string? status = null, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        var cfg = await _settings.GetSettingsAsync();
        using var conn = _ctx.CreateConnection();

        var members = (await conn.QueryAsync<Member>(
            """
            SELECT m.*, p.name AS plan_name, p.duration_days AS plan_duration_days, p.price AS plan_price
            FROM members m
            LEFT JOIN plans p ON p.id = m.plan_id
            ORDER BY m.id DESC
            """)).ToList();

        var checkedInIds = (await conn.QueryAsync<int>(
            "SELECT member_id FROM attendance WHERE attendance_date = @Today",
            new { Today = todayStr })).ToHashSet();

        var result = new List<EnrichedMemberDto>(members.Count);
        foreach (var m in members)
        {
            var (daysRemaining, computedStatus) = ComputeStatus(m.Status, m.SubscriptionEnd, todayStr, cfg.RenewalAlertDaysBefore);
            result.Add(new EnrichedMemberDto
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
                CheckedInToday = checkedInIds.Contains(m.Id),
                CurrentStreak = await ComputeStreakAsync(m.Id, todayStr),
            });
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
        using var conn = _ctx.CreateConnection();

        var m = await conn.QueryFirstOrDefaultAsync<Member>(
            """
            SELECT m.*, p.name AS plan_name, p.duration_days AS plan_duration_days, p.price AS plan_price
            FROM members m
            LEFT JOIN plans p ON p.id = m.plan_id
            WHERE m.id = @Id
            """,
            new { Id = id });
        if (m is null) return null;

        var (daysRemaining, computedStatus) = ComputeStatus(m.Status, m.SubscriptionEnd, todayStr, cfg.RenewalAlertDaysBefore);
        var checkedIn = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*)::int FROM attendance WHERE member_id = @Id AND attendance_date = @Today",
            new { Id = id, Today = todayStr }) > 0;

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
            CheckedInToday = checkedIn,
            CurrentStreak = await ComputeStreakAsync(m.Id, todayStr),
        };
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
        using var conn = _ctx.CreateConnection();
        var plan = await conn.QueryFirstOrDefaultAsync<Plan>("SELECT * FROM plans WHERE id = @PlanId", new { PlanId = planId })
            ?? throw new KeyNotFoundException("Selected membership plan not found");

        var start = string.IsNullOrWhiteSpace(subscriptionStart) ? DateHelper.ToDateString() : subscriptionStart;
        var end = string.IsNullOrWhiteSpace(subscriptionEnd) ? DateHelper.AddDays(start, plan.DurationDays) : subscriptionEnd;
        var maxId = await conn.ExecuteScalarAsync<int>("SELECT COALESCE(MAX(id), 0)::int FROM members");
        var code = $"GYM-{1001 + maxId}";
        var normalizedPhone = DateHelper.NormalizePhone(phone);
        var now = DateHelper.NowIsoLocal();

        var memberId = await conn.ExecuteScalarAsync<int>(
            """
            INSERT INTO members (
              member_code, full_name, phone, email, gender, goal, plan_id,
              subscription_start, subscription_end, status, whatsapp_opt_in, notes, pin_hash, created_at, updated_at
            ) VALUES (
              @Code, @FullName, @Phone, @Email, @Gender, @Goal, @PlanId,
              @Start, @End, 'active', @OptIn, @Notes, @PinHash, @Now, @Now
            ) RETURNING id
            """,
            new
            {
                Code = code,
                FullName = fullName.Trim(),
                Phone = normalizedPhone,
                Email = email?.Trim() ?? "",
                Gender = string.IsNullOrWhiteSpace(gender) ? "other" : gender,
                Goal = string.IsNullOrWhiteSpace(goal) ? "General Fitness" : goal.Trim(),
                PlanId = plan.Id,
                Start = start,
                End = end,
                OptIn = whatsappOptIn ? 1 : 0,
                Notes = notes?.Trim() ?? "",
                PinHash = BCrypt.Net.BCrypt.HashPassword(pin, 8),
                Now = now
            });

        await conn.ExecuteAsync(
            """
            INSERT INTO payments (member_id, plan_id, amount, payment_method, period_start, period_end, paid_at, notes)
            VALUES (@MemberId, @PlanId, @Amount, @Method, @Start, @End, @Now, 'Initial membership enrollment')
            """,
            new
            {
                MemberId = memberId,
                PlanId = plan.Id,
                Amount = amountPaid ?? plan.Price,
                Method = string.IsNullOrWhiteSpace(paymentMethod) ? "upi" : paymentMethod,
                Start = start,
                End = end,
                Now = now
            });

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
        using var conn = _ctx.CreateConnection();
        var existing = await conn.QueryFirstOrDefaultAsync<Member>("SELECT * FROM members WHERE id = @Id", new { Id = id });
        if (existing is null) return null;

        await conn.ExecuteAsync(
            """
            UPDATE members SET
              full_name = @FullName,
              phone = @Phone,
              email = @Email,
              gender = @Gender,
              goal = @Goal,
              plan_id = @PlanId,
              subscription_start = @SubStart,
              subscription_end = @SubEnd,
              status = @Status,
              whatsapp_opt_in = @OptIn,
              notes = @Notes,
              updated_at = @Now
            WHERE id = @Id
            """,
            new
            {
                Id = id,
                FullName = fullName is not null ? fullName.Trim() : existing.FullName,
                Phone = phone is not null ? DateHelper.NormalizePhone(phone) : existing.Phone,
                Email = email is not null ? email.Trim() : existing.Email,
                Gender = gender ?? existing.Gender,
                Goal = goal is not null ? goal.Trim() : existing.Goal,
                PlanId = planId ?? existing.PlanId,
                SubStart = subscriptionStart ?? existing.SubscriptionStart,
                SubEnd = subscriptionEnd ?? existing.SubscriptionEnd,
                Status = status ?? existing.Status,
                OptIn = whatsappOptIn.HasValue ? (whatsappOptIn.Value ? 1 : 0) : existing.WhatsappOptIn,
                Notes = notes is not null ? notes.Trim() : existing.Notes,
                Now = DateHelper.NowIsoLocal()
            });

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
        using var conn = _ctx.CreateConnection();
        var existing = await conn.QueryFirstOrDefaultAsync<Member>("SELECT * FROM members WHERE id = @Id", new { Id = memberId })
            ?? throw new KeyNotFoundException("Member not found");

        var targetPlanId = planId ?? existing.PlanId
            ?? throw new InvalidOperationException("Plan ID is required to renew subscription");

        var plan = await conn.QueryFirstOrDefaultAsync<Plan>("SELECT * FROM plans WHERE id = @PlanId", new { PlanId = targetPlanId })
            ?? throw new KeyNotFoundException("Selected plan not found");

        todayStr ??= DateHelper.ToDateString();
        var baseDate = DateHelper.DiffDays(todayStr, existing.SubscriptionEnd) >= 0
            ? DateHelper.AddDays(existing.SubscriptionEnd, 1)
            : todayStr;
        var newStart = baseDate;
        var newEnd = DateHelper.AddDays(newStart, plan.DurationDays);
        var paidAmount = amount ?? plan.Price;
        var now = DateHelper.NowIsoLocal();

        await conn.ExecuteAsync(
            """
            UPDATE members SET
              plan_id = @PlanId,
              subscription_start = @NewStart,
              subscription_end = @NewEnd,
              status = 'active',
              updated_at = @Now
            WHERE id = @Id
            """,
            new { Id = memberId, PlanId = plan.Id, NewStart = newStart, NewEnd = newEnd, Now = now });

        await conn.ExecuteAsync(
            """
            INSERT INTO payments (member_id, plan_id, amount, payment_method, period_start, period_end, paid_at, notes)
            VALUES (@MemberId, @PlanId, @Amount, @Method, @NewStart, @NewEnd, @Now, @Notes)
            """,
            new
            {
                MemberId = memberId,
                PlanId = plan.Id,
                Amount = paidAmount,
                Method = string.IsNullOrWhiteSpace(paymentMethod) ? "upi" : paymentMethod,
                NewStart = newStart,
                NewEnd = newEnd,
                Now = now,
                Notes = string.IsNullOrWhiteSpace(notes) ? "Subscription renewal" : notes.Trim()
            });

        return ((await GetMemberByIdAsync(memberId, todayStr))!, newStart, newEnd, paidAmount);
    }

    public async Task<bool> DeleteMemberAsync(int id)
    {
        using var conn = _ctx.CreateConnection();
        var affected = await conn.ExecuteAsync("DELETE FROM members WHERE id = @Id", new { Id = id });
        return affected > 0;
    }
}
