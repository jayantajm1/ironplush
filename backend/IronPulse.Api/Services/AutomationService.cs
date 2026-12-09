using IronPulse.Api.Models;
using IronPulse.Api.Repositories;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public class AutomationService : IAutomationService
{
    private readonly IAnnouncementRepository _announcementRepo;
    private readonly IMotivationTemplateRepository _templateRepo;
    private readonly IWhatsAppLogRepository _whatsAppLogRepo;
    private readonly ISettingsService _settings;
    private readonly IMemberService _members;
    private readonly IAttendanceService _attendance;
    private readonly IWhatsAppService _whatsapp;

    public AutomationService(
        IAnnouncementRepository announcementRepo,
        IMotivationTemplateRepository templateRepo,
        IWhatsAppLogRepository whatsAppLogRepo,
        ISettingsService settings,
        IMemberService members,
        IAttendanceService attendance,
        IWhatsAppService whatsapp)
    {
        _announcementRepo = announcementRepo;
        _templateRepo = templateRepo;
        _whatsAppLogRepo = whatsAppLogRepo;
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

        var dedupeKeys = candidates.Select(m => $"renewal_alert:{m.Id}:{m.SubscriptionEnd}:{todayStr}").ToArray();
        var sentSet = await _whatsAppLogRepo.GetExistingDedupeKeysAsync(dedupeKeys);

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
        var ann = await _announcementRepo.GetByIdAsync(announcementId)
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
        await _announcementRepo.UpdateStatusSendingAsync(announcementId);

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
        await _announcementRepo.UpdateDispatchResultAsync(
            announcementId, finalStatus, DateHelper.NowIsoLocal(), recipients.Count, sentCount, failedCount);

        return (await _announcementRepo.GetByIdAsync(announcementId))!;
    }

    public async Task<int> RunDueScheduledAnnouncementsAsync(string? nowLocalStr = null)
    {
        nowLocalStr ??= DateHelper.NowIsoLocal();
        var dueIds = await _announcementRepo.GetDueScheduledIdsAsync(nowLocalStr);
        foreach (var id in dueIds)
            await DispatchAnnouncementAsync(id, nowLocalStr[..10]);
        return dueIds.Count;
    }

    public Task<List<MotivationTemplate>> ListMotivationTemplatesAsync()
        => _templateRepo.GetAllAsync();

    public Task<MotivationTemplate> CreateMotivationTemplateAsync(string title, string category, string messageTemplate)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(messageTemplate))
            throw new HttpStatusException(400, "Invalid template");
        return _templateRepo.CreateAsync(title.Trim(), category, messageTemplate.Trim(), DateHelper.NowIsoLocal());
    }

    public async Task<MotivationTemplate?> UpdateMotivationTemplateAsync(
        int id, string? title, string? category, string? messageTemplate, bool? isActive)
    {
        var existing = await _templateRepo.GetByIdAsync(id);
        if (existing is null) return null;

        return await _templateRepo.UpdateAsync(
            id,
            !string.IsNullOrWhiteSpace(title) ? title.Trim() : existing.Title,
            !string.IsNullOrWhiteSpace(category) ? category : existing.Category,
            !string.IsNullOrWhiteSpace(messageTemplate) ? messageTemplate.Trim() : existing.MessageTemplate,
            isActive.HasValue ? (isActive.Value ? 1 : 0) : existing.IsActive);
    }

    public Task<bool> DeleteMotivationTemplateAsync(int id)
        => _templateRepo.DeleteByIdAsync(id);

    public Task<List<Announcement>> ListAnnouncementsAsync()
        => _announcementRepo.GetAllAsync();

    public async Task<Announcement> CreateAnnouncementAsync(
        string title, string message, string? audience, string? channel, string? mode, string? scheduledAt)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(message))
            throw new HttpStatusException(400, "Title and message are required");

        var resolvedMode = mode ?? "now";
        if (resolvedMode == "schedule" && string.IsNullOrWhiteSpace(scheduledAt))
            throw new HttpStatusException(400, "scheduled_at is required for scheduled announcements");

        var ann = await _announcementRepo.CreateAsync(
            title.Trim(),
            message.Trim(),
            audience ?? "all",
            channel ?? "whatsapp",
            resolvedMode == "schedule" ? "scheduled" : "draft",
            resolvedMode == "schedule" ? scheduledAt : null,
            DateHelper.NowIsoLocal());

        return resolvedMode == "now" ? await DispatchAnnouncementAsync(ann.Id) : ann;
    }

    public Task<bool> DeleteAnnouncementAsync(int id)
        => _announcementRepo.DeleteByIdAsync(id);

    public Task<List<WhatsAppLog>> ListWhatsAppLogsAsync(string? type = "all", int limit = 100)
    {
        var capped = Math.Min(limit <= 0 ? 100 : limit, 300);
        return _whatsAppLogRepo.ListAsync(type, capped);
    }
}
