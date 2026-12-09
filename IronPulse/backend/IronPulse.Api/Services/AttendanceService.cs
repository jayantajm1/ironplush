using Dapper;
using IronPulse.Api.Data;
using IronPulse.Api.Models;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public class AttendanceService
{
    private readonly IDapperContext _ctx;
    private readonly SettingsService _settings;
    private readonly MemberService _members;

    public AttendanceService(IDapperContext ctx, SettingsService settings, MemberService members)
    {
        _ctx = ctx;
        _settings = settings;
        _members = members;
    }

    public static string RenderTemplate(string template, string name, string gymName, int streak, string goal)
        => template
            .Replace("{{name}}", name)
            .Replace("{{gymName}}", gymName)
            .Replace("{{streak}}", streak.ToString())
            .Replace("{{goal}}", goal);

    public async Task<GreetingPayload> PickDailyMotivationAsync(int memberId, string fullName, string goal, int streak, string? dateStr = null)
    {
        dateStr ??= DateHelper.ToDateString();
        var cfg = await _settings.GetSettingsAsync();
        using var conn = _ctx.CreateConnection();
        var templates = (await conn.QueryAsync<MotivationTemplate>(
            "SELECT * FROM motivation_templates WHERE is_active = 1 ORDER BY id")).ToList();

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

        using var conn = _ctx.CreateConnection();
        var existing = await conn.QueryFirstOrDefaultAsync<Attendance>(
            "SELECT * FROM attendance WHERE member_id = @MemberId AND attendance_date = @DateStr",
            new { MemberId = memberId, DateStr = dateStr });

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
        var attendanceId = await conn.ExecuteScalarAsync<int>(
            """
            INSERT INTO attendance (member_id, attendance_date, check_in_time, source, greeting_shown, created_at)
            VALUES (@MemberId, @DateStr, @NowTs, @Source, '', @NowTs)
            RETURNING id
            """,
            new { MemberId = memberId, DateStr = dateStr, NowTs = nowTs, Source = source });

        var updatedStreak = await _members.ComputeStreakAsync(memberId, dateStr);
        var greeting = await PickDailyMotivationAsync(member.Id, member.FullName, member.Goal, updatedStreak, dateStr);

        await conn.ExecuteAsync(
            "UPDATE attendance SET greeting_shown = @Msg WHERE id = @Id",
            new { Msg = greeting.Message, Id = attendanceId });

        var row = await conn.QueryFirstAsync<Attendance>("SELECT * FROM attendance WHERE id = @Id", new { Id = attendanceId });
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

    public async Task<bool> MarkCheckOutAsync(int memberId, string? dateStr = null)
    {
        dateStr ??= DateHelper.ToDateString();
        using var conn = _ctx.CreateConnection();
        var affected = await conn.ExecuteAsync(
            """
            UPDATE attendance SET check_out_time = @NowTs
            WHERE member_id = @MemberId AND attendance_date = @DateStr AND check_out_time IS NULL
            """,
            new { NowTs = DateHelper.NowIsoLocal(), MemberId = memberId, DateStr = dateStr });
        return affected > 0;
    }

    public async Task<List<dynamic>> GetAttendanceForDateAsync(string? dateStr = null)
    {
        dateStr ??= DateHelper.ToDateString();
        using var conn = _ctx.CreateConnection();
        var rows = await conn.QueryAsync(
            """
            SELECT a.id, a.member_id, a.attendance_date, a.check_in_time, a.check_out_time,
                   a.source, a.greeting_shown, m.full_name, m.member_code, m.phone,
                   m.subscription_end, p.name AS plan_name
            FROM attendance a
            JOIN members m ON m.id = a.member_id
            LEFT JOIN plans p ON p.id = m.plan_id
            WHERE a.attendance_date = @DateStr
            ORDER BY a.check_in_time DESC
            """,
            new { DateStr = dateStr });
        return rows.ToList();
    }
}
