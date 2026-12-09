using Dapper;
using IronPulse.Api.Data;
using IronPulse.Api.Models;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public class AutomationService
{
    private readonly IDapperContext _ctx;
    private readonly SettingsService _settings;
    private readonly MemberService _members;
    private readonly AttendanceService _attendance;
    private readonly WhatsAppService _whatsapp;

    public AutomationService(
        IDapperContext ctx,
        SettingsService settings,
        MemberService members,
        AttendanceService attendance,
        WhatsAppService whatsapp)
    {
        _ctx = ctx;
        _settings = settings;
        _members = members;
        _attendance = attendance;
        _whatsapp = whatsapp;
    }

    public static string BuildRenewalAlertMessage(EnrichedMemberDto member, string gymName)
    {
        var planLabel = member.PlanName ?? "gym";
        var streakNote = member.CurrentStreak > 0 ? $" Keep your {member.CurrentStreak}-day streak going!" : "";

        if (member.DaysRemaining <= 0)
            return $"Hi {member.FullName}, urgent reminder from {gymName}: your {planLabel} membership expires TODAY ({member.SubscriptionEnd}). Renew today to keep uninterrupted access!{streakNote}";
        if (member.DaysRemaining == 1)
            return $"Hi {member.FullName}, reminder from {gymName}: your {planLabel} membership expires TOMORROW ({member.SubscriptionEnd}). Renew now so you don't miss a workout!{streakNote}";
        return $"Hi {member.FullName}, friendly reminder from {gymName}: your {planLabel} membership ends in {member.DaysRemaining} days (on {member.SubscriptionEnd}). Renew early to stay unstoppable!{streakNote}";
    }

    public async Task<List<RenewalCandidateDto>> GetRenewalAlertCandidatesAsync(string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        var cfg = await _settings.GetSettingsAsync();
        var members = await _members.ListMembersAsync(todayStr: todayStr);
        var candidates = members.Where(m => m.ComputedStatus == "expiring_soon" && m.Status == "active").ToList();

        using var conn = _ctx.CreateConnection();
        var dedupeKeys = candidates.Select(m => $"renewal_alert:{m.Id}:{m.SubscriptionEnd}:{todayStr}").ToArray();
        var sentSet = dedupeKeys.Length > 0
            ? (await conn.QueryAsync<string>(
                "SELECT dedupe_key FROM whatsapp_logs WHERE dedupe_key = ANY(@Keys)",
                new { Keys = dedupeKeys })).ToHashSet()
            : new HashSet<string>();

        return candidates.Select(m =>
        {
            var key = $"renewal_alert:{m.Id}:{m.SubscriptionEnd}:{todayStr}";
            return new RenewalCandidateDto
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
                DaysRemaining = m.DaysRemaining,
                ComputedStatus = m.ComputedStatus,
                CheckedInToday = m.CheckedInToday,
                CurrentStreak = m.CurrentStreak,
                PreviewMessage = BuildRenewalAlertMessage(m, cfg.GymName),
                AlreadySentToday = sentSet.Contains(key)
            };
        }).ToList();
    }

    public async Task<JobRunSummary> RunDailyGreetingJobAsync(string? todayStr = null, bool skipDedupe = false)
    {
        todayStr ??= DateHelper.ToDateString();
        var members = (await _members.ListMembersAsync(todayStr: todayStr))
            .Where(m => m.WhatsappOptIn == 1 && m.ComputedStatus is "active" or "expiring_soon")
            .ToList();

        int sent = 0, skipped = 0, failed = 0;
        foreach (var m in members)
        {
            var motivation = await _attendance.PickDailyMotivationAsync(m.Id, m.FullName, m.Goal, m.CurrentStreak, todayStr);
            var key = skipDedupe ? null : $"daily_greeting:{m.Id}:{todayStr}";
            var res = await _whatsapp.SendMessageAsync(new SendWhatsAppInput(
                m.Id, m.FullName, m.Phone, "daily_greeting", motivation.Message, key));

            if (res.SkippedDuplicate) skipped++;
            else if (res.Sent) sent++;
            else failed++;
        }
        return new JobRunSummary(members.Count, sent, skipped, failed);
    }

    public async Task<JobRunSummary> RunRenewalAlertsJobAsync(string? todayStr = null, bool skipDedupe = false)
    {
        todayStr ??= DateHelper.ToDateString();
        var candidates = (await GetRenewalAlertCandidatesAsync(todayStr))
            .Where(m => m.WhatsappOptIn == 1)
            .ToList();

        int sent = 0, skipped = 0, failed = 0;
        foreach (var m in candidates)
        {
            var key = skipDedupe ? null : $"renewal_alert:{m.Id}:{m.SubscriptionEnd}:{todayStr}";
            var res = await _whatsapp.SendMessageAsync(new SendWhatsAppInput(
                m.Id, m.FullName, m.Phone, "renewal_alert", m.PreviewMessage, key));

            if (res.SkippedDuplicate) skipped++;
            else if (res.Sent) sent++;
            else failed++;
        }
        return new JobRunSummary(candidates.Count, sent, skipped, failed);
    }

    public async Task<Announcement> DispatchAnnouncementAsync(int announcementId, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        using var conn = _ctx.CreateConnection();
        var ann = await conn.QueryFirstOrDefaultAsync<Announcement>(
            "SELECT * FROM announcements WHERE id = @Id", new { Id = announcementId })
            ?? throw new KeyNotFoundException("Announcement not found");

        var cfg = await _settings.GetSettingsAsync();
        var members = (await _members.ListMembersAsync(todayStr: todayStr))
            .Where(m => m.WhatsappOptIn == 1 && m.Status != "inactive");

        var recipients = ann.Audience switch
        {
            "active" => members.Where(m => m.ComputedStatus is "active" or "expiring_soon").ToList(),
            "expiring_soon" => members.Where(m => m.ComputedStatus == "expiring_soon").ToList(),
            "expired" => members.Where(m => m.ComputedStatus == "expired").ToList(),
            _ => members.ToList()
        };

        var fullBody = $"📢 *{cfg.GymName} Announcement: {ann.Title}*\n\n{ann.Message}";
        await conn.ExecuteAsync("UPDATE announcements SET status = 'sending' WHERE id = @Id", new { Id = announcementId });

        int sentCount = 0, failedCount = 0;
        if (ann.Channel is "whatsapp" or "both")
        {
            foreach (var member in recipients)
            {
                var res = await _whatsapp.SendMessageAsync(new SendWhatsAppInput(
                    member.Id, member.FullName, member.Phone, "announcement", fullBody,
                    $"announcement:{announcementId}:{member.Id}", announcementId));
                if (res.Sent || res.SkippedDuplicate) sentCount++;
                else failedCount++;
            }
        }
        else
        {
            sentCount = recipients.Count;
        }

        var finalStatus = recipients.Count > 0 && sentCount == 0 && failedCount > 0 ? "failed" : "sent";
        var sentAt = DateHelper.NowIsoLocal();
        await conn.ExecuteAsync(
            """
            UPDATE announcements
            SET status = @Status, sent_at = @SentAt, total_recipients = @Total, sent_count = @Sent, failed_count = @Failed
            WHERE id = @Id
            """,
            new { Status = finalStatus, SentAt = sentAt, Total = recipients.Count, Sent = sentCount, Failed = failedCount, Id = announcementId });

        return await conn.QueryFirstAsync<Announcement>("SELECT * FROM announcements WHERE id = @Id", new { Id = announcementId });
    }

    public async Task<int> RunDueScheduledAnnouncementsAsync(string? nowLocalStr = null)
    {
        nowLocalStr ??= DateHelper.NowIsoLocal();
        using var conn = _ctx.CreateConnection();
        var dueIds = (await conn.QueryAsync<int>(
            """
            SELECT id FROM announcements
            WHERE status = 'scheduled' AND scheduled_at IS NOT NULL AND scheduled_at <= @NowStr
            ORDER BY scheduled_at ASC
            """,
            new { NowStr = nowLocalStr })).ToList();

        foreach (var id in dueIds)
            await DispatchAnnouncementAsync(id, nowLocalStr[..10]);
        return dueIds.Count;
    }
}
