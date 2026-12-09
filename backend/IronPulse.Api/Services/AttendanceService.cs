using IronPulse.Api.Models;
using IronPulse.Api.Repositories;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public class AttendanceService : IAttendanceService
{
    private readonly IAttendanceRepository _attendanceRepo;
    private readonly IMotivationTemplateRepository _templateRepo;
    private readonly IMemberRepository _memberRepo;
    private readonly ISettingsService _settings;
    private readonly IMemberService _members;

    public AttendanceService(
        IAttendanceRepository attendanceRepo,
        IMotivationTemplateRepository templateRepo,
        IMemberRepository memberRepo,
        ISettingsService settings,
        IMemberService members)
    {
        _attendanceRepo = attendanceRepo;
        _templateRepo = templateRepo;
        _memberRepo = memberRepo;
        _settings = settings;
        _members = members;
    }

    public static string RenderTemplate(string template, string name, string gymName, int streak, string goal)
        => template
            .Replace("{{name}}", name)
            .Replace("{{gymName}}", gymName)
            .Replace("{{streak}}", streak.ToString())
            .Replace("{{goal}}", goal);

    public async Task<GreetingPayload> PickDailyMotivationAsync(
        int memberId, string fullName, string goal, int streak, string? dateStr = null)
    {
        dateStr ??= DateHelper.ToDateString();
        var cfg = await _settings.GetSettingsAsync();
        var templates = await _templateRepo.ListActiveAsync();

        if (templates.Count == 0)
        {
            return new GreetingPayload("Daily Boost", "morning",
                $"Good day {fullName}! Stay focused on {goal} at {cfg.GymName}. Streak: {streak} days!");
        }

        var daySeed = int.Parse(dateStr.Replace("-", ""));
        var idx = Math.Abs(daySeed + memberId) % templates.Count;
        var chosen = templates[idx];
        return new GreetingPayload(
            chosen.Title,
            chosen.Category,
            RenderTemplate(chosen.MessageTemplate, fullName, cfg.GymName, streak, goal));
    }

    public async Task<object> MarkAttendanceAsync(int memberId, string source = "mobile", string? dateStr = null)
    {
        dateStr ??= DateHelper.ToDateString();
        var member = await _members.GetMemberByIdAsync(memberId, dateStr)
            ?? throw new KeyNotFoundException("Member not found");

        string? subscriptionWarning = null;
        if (member.ComputedStatus == "expired")
        {
            subscriptionWarning = $"Subscription expired {Math.Abs(member.DaysRemaining)} day(s) ago ({member.SubscriptionEnd}). Please renew!";
        }
        else if (member.ComputedStatus == "expiring_soon")
        {
            subscriptionWarning = member.DaysRemaining == 0
                ? $"Subscription expires TODAY ({member.SubscriptionEnd})!"
                : $"Subscription expires in {member.DaysRemaining} day(s) ({member.SubscriptionEnd}).";
        }

        var existing = await _attendanceRepo.GetByMemberAndDateAsync(memberId, dateStr);
        if (existing is not null)
        {
            var g = await PickDailyMotivationAsync(member.Id, member.FullName, member.Goal, member.CurrentStreak, dateStr);
            return new
            {
                alreadyCheckedIn = true,
                member,
                attendance = existing,
                greeting = new
                {
                    title = g.Title,
                    category = g.Category,
                    message = string.IsNullOrEmpty(existing.GreetingShown) ? g.Message : existing.GreetingShown
                },
                subscriptionWarning
            };
        }

        var nowTs = DateHelper.NowIsoLocal();
        var attendanceId = await _attendanceRepo.CreateAsync(memberId, dateStr, nowTs, source, "", nowTs);

        var updatedStreak = await _members.ComputeStreakAsync(memberId, dateStr);
        var greeting = await PickDailyMotivationAsync(member.Id, member.FullName, member.Goal, updatedStreak, dateStr);
        await _attendanceRepo.UpdateGreetingAsync(attendanceId, greeting.Message);

        var row = await _attendanceRepo.GetByIdAsync(attendanceId);
        var updatedMember = (await _members.GetMemberByIdAsync(memberId, dateStr))!;
        return new
        {
            alreadyCheckedIn = false,
            member = updatedMember,
            attendance = row,
            greeting = new { title = greeting.Title, category = greeting.Category, message = greeting.Message },
            subscriptionWarning
        };
    }

    public async Task<object> KioskCheckInByCodeAsync(string memberCode)
    {
        if (string.IsNullOrWhiteSpace(memberCode))
            throw new HttpStatusException(400, "Member code is required");

        var memberId = await _memberRepo.FindIdByCodeOrPhoneAsync(memberCode.Trim());
        if (!memberId.HasValue)
            throw new KeyNotFoundException("No member found with that code or phone");

        return await MarkAttendanceAsync(memberId.Value, "qr");
    }

    public Task<bool> MarkCheckOutAsync(int memberId, string? dateStr = null)
    {
        dateStr ??= DateHelper.ToDateString();
        return _attendanceRepo.MarkCheckOutAsync(memberId, dateStr, DateHelper.NowIsoLocal());
    }

    public Task<List<AttendanceWithMemberDto>> GetAttendanceForDateAsync(string? dateStr = null)
    {
        dateStr ??= DateHelper.ToDateString();
        return _attendanceRepo.GetAttendanceForDateWithMembersAsync(dateStr);
    }
}
