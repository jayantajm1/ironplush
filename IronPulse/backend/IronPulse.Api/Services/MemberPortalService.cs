using Dapper;
using IronPulse.Api.Data;
using IronPulse.Api.Models;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public class MemberPortalService
{
    private readonly IDapperContext _ctx;
    private readonly SettingsService _settings;
    private readonly MemberService _members;
    private readonly AttendanceService _attendance;

    public MemberPortalService(
        IDapperContext ctx,
        SettingsService settings,
        MemberService members,
        AttendanceService attendance)
    {
        _ctx = ctx;
        _settings = settings;
        _members = members;
        _attendance = attendance;
    }

    public async Task<Member?> AuthenticateMemberAsync(string identifier, string pin)
    {
        var trimmed = identifier.Trim();
        var normalized = DateHelper.NormalizePhone(trimmed);
        using var conn = _ctx.CreateConnection();

        var member = await conn.QueryFirstOrDefaultAsync<Member>(
            """
            SELECT * FROM members
            WHERE UPPER(member_code) = UPPER(@Trimmed) OR phone = @Trimmed OR phone = @Normalized
            """,
            new { Trimmed = trimmed, Normalized = normalized });

        if (member is null || member.Status == "inactive") return null;

        var validPin = !string.IsNullOrEmpty(member.PinHash)
            ? BCrypt.Net.BCrypt.Verify(pin, member.PinHash)
            : pin == "1234";

        if (!validPin) return null;

        if (string.IsNullOrEmpty(member.PinHash))
        {
            await conn.ExecuteAsync("UPDATE members SET pin_hash = @Hash WHERE id = @Id",
                new { Hash = BCrypt.Net.BCrypt.HashPassword("1234", 8), member.Id });
        }
        return member;
    }

    public async Task UpdateMemberPinAsync(int memberId, string currentPin, string newPin)
    {
        using var conn = _ctx.CreateConnection();
        var member = await conn.QueryFirstOrDefaultAsync<Member>("SELECT id, pin_hash FROM members WHERE id = @Id", new { Id = memberId })
            ?? throw new KeyNotFoundException("Member not found");

        var matches = !string.IsNullOrEmpty(member.PinHash)
            ? BCrypt.Net.BCrypt.Verify(currentPin, member.PinHash)
            : currentPin == "1234";
        if (!matches) throw new InvalidOperationException("Current PIN is incorrect");

        await conn.ExecuteAsync("UPDATE members SET pin_hash = @Hash, updated_at = @Now WHERE id = @Id",
            new { Hash = BCrypt.Net.BCrypt.HashPassword(newPin, 8), Now = DateHelper.NowIsoLocal(), Id = memberId });
    }

    public async Task<object> GetOverviewAsync(int memberId, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        var memberDto = await _members.GetMemberByIdAsync(memberId, todayStr)
            ?? throw new KeyNotFoundException("Member not found");

        using var conn = _ctx.CreateConnection();
        var memberEntity = await conn.QueryFirstAsync<Member>(
            "SELECT weekly_workout_target, weekly_goal_note, current_weight_kg, target_weight_kg FROM members WHERE id = @Id",
            new { Id = memberId });
        var cfg = await _settings.GetSettingsAsync();

        var weekStart = DateHelper.GetWeekStartDate(todayStr);
        var weekEnd = DateHelper.AddDays(weekStart, 6);
        var weekCount = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*)::int FROM attendance WHERE member_id = @Id AND attendance_date BETWEEN @Start AND @End",
            new { Id = memberId, Start = weekStart, End = weekEnd });

        var todayRecord = await conn.QueryFirstOrDefaultAsync<Attendance>(
            "SELECT * FROM attendance WHERE member_id = @Id AND attendance_date = @Today",
            new { Id = memberId, Today = todayStr });

        var motivation = await _attendance.PickDailyMotivationAsync(
            memberDto.Id, memberDto.FullName, memberDto.Goal, memberDto.CurrentStreak, todayStr);

        var announcements = (await conn.QueryAsync(
            "SELECT id, title, message, audience, sent_at, created_at FROM announcements WHERE status = 'sent' ORDER BY id DESC LIMIT 5")).ToList();

        var payments = (await conn.QueryAsync(
            """
            SELECT p.id, p.amount, p.payment_method, p.period_start, p.period_end, p.paid_at, pl.name AS plan_name
            FROM payments p
            LEFT JOIN plans pl ON pl.id = p.plan_id
            WHERE p.member_id = @Id
            ORDER BY p.paid_at DESC
            LIMIT 10
            """,
            new { Id = memberId })).ToList();

        var plans = await GetDailyPlansAsync(memberId, todayStr);

        return new
        {
            today = todayStr,
            gymName = cfg.GymName,
            currencySymbol = cfg.CurrencySymbol,
            member = memberDto,
            todayAttendance = todayRecord is null ? null : new
            {
                id = todayRecord.Id,
                attendance_date = todayRecord.AttendanceDate,
                check_in_time = todayRecord.CheckInTime,
                check_out_time = todayRecord.CheckOutTime,
                source = todayRecord.Source,
                greeting_shown = todayRecord.GreetingShown,
                duration_minutes = DateHelper.ComputeDurationMinutes(todayRecord.CheckInTime, todayRecord.CheckOutTime)
            },
            weeklyGoal = new
            {
                weekStart,
                weekEnd,
                targetWorkouts = memberEntity.WeeklyWorkoutTarget > 0 ? memberEntity.WeeklyWorkoutTarget : 5,
                completedWorkouts = weekCount,
                goalNote = string.IsNullOrWhiteSpace(memberEntity.WeeklyGoalNote) ? "Train consistently this week" : memberEntity.WeeklyGoalNote,
                currentWeightKg = memberEntity.CurrentWeightKg,
                targetWeightKg = memberEntity.TargetWeightKg
            },
            dailyMotivation = new { title = motivation.Title, category = motivation.Category, message = motivation.Message },
            planProgress = new
            {
                workoutDone = plans.WorkoutItems.Count(w => w.CompletedToday),
                workoutTotal = plans.WorkoutItems.Count,
                mealsDone = plans.MealItems.Count(m => m.CompletedToday),
                mealsTotal = plans.MealItems.Count
            },
            announcements,
            payments
        };
    }

    public async Task<object> GetAttendanceStatsAsync(int memberId, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        var member = await _members.GetMemberByIdAsync(memberId, todayStr)
            ?? throw new KeyNotFoundException("Member not found");

        using var conn = _ctx.CreateConnection();
        var rows = (await conn.QueryAsync<Attendance>(
            "SELECT id, attendance_date, check_in_time, check_out_time, source, greeting_shown FROM attendance WHERE member_id = @Id ORDER BY attendance_date DESC LIMIT 60",
            new { Id = memberId })).ToList();

        var weekStart = DateHelper.GetWeekStartDate(todayStr);
        var monthPrefix = todayStr[..7];
        int totalMinutes = 0, completedSessions = 0, thisWeekCount = 0, thisMonthCount = 0;

        var records = rows.Select(r =>
        {
            var dur = DateHelper.ComputeDurationMinutes(r.CheckInTime, r.CheckOutTime);
            if (string.CompareOrdinal(r.AttendanceDate, weekStart) >= 0 && string.CompareOrdinal(r.AttendanceDate, todayStr) <= 0)
                thisWeekCount++;
            if (r.AttendanceDate.StartsWith(monthPrefix))
                thisMonthCount++;
            if (dur.HasValue)
            {
                totalMinutes += dur.Value;
                completedSessions++;
            }
            return new
            {
                id = r.Id,
                attendance_date = r.AttendanceDate,
                check_in_time = r.CheckInTime,
                check_out_time = r.CheckOutTime,
                source = r.Source,
                greeting_shown = r.GreetingShown,
                duration_minutes = dur
            };
        }).ToList();

        return new
        {
            summary = new
            {
                currentStreak = member.CurrentStreak,
                thisWeekCount,
                thisMonthCount,
                totalSessions = records.Count,
                totalWorkoutMinutes = totalMinutes,
                avgWorkoutMinutes = completedSessions > 0 ? (int)Math.Round((double)totalMinutes / completedSessions) : 0
            },
            records
        };
    }

    public sealed record WorkoutItemDto(
        int Id, string DayLabel, string FocusTitle, string ExerciseName,
        string SetsReps, int RestSeconds, string Notes, bool CompletedToday);

    public sealed record MealItemDto(
        int Id, string MealSlot, string Title, string ItemsDescription,
        int Calories, int ProteinG, int CarbsG, int FatsG, bool CompletedToday);

    public sealed record DailyPlansResult(
        string Date, string FocusTitle,
        List<WorkoutItemDto> WorkoutItems, List<MealItemDto> MealItems,
        object MacroTotals);

    public async Task<DailyPlansResult> GetDailyPlansAsync(int memberId, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        using var conn = _ctx.CreateConnection();

        var customWorkouts = (await conn.QueryAsync<WorkoutPlanItem>(
            "SELECT * FROM workout_plan_items WHERE member_id = @Id ORDER BY sort_order ASC, id ASC",
            new { Id = memberId })).ToList();

        var workouts = customWorkouts.Count > 0
            ? customWorkouts
            : (await conn.QueryAsync<WorkoutPlanItem>(
                "SELECT * FROM workout_plan_items WHERE member_id IS NULL ORDER BY sort_order ASC, id ASC")).ToList();

        var doneWorkoutIds = (await conn.QueryAsync<int>(
            "SELECT item_id FROM workout_completions WHERE member_id = @Id AND completed_date = @Today",
            new { Id = memberId, Today = todayStr })).ToHashSet();

        var customMeals = (await conn.QueryAsync<MealPlanItem>(
            "SELECT * FROM meal_plan_items WHERE member_id = @Id ORDER BY sort_order ASC, id ASC",
            new { Id = memberId })).ToList();

        var meals = customMeals.Count > 0
            ? customMeals
            : (await conn.QueryAsync<MealPlanItem>(
                "SELECT * FROM meal_plan_items WHERE member_id IS NULL ORDER BY sort_order ASC, id ASC")).ToList();

        var doneMealIds = (await conn.QueryAsync<int>(
            "SELECT item_id FROM meal_completions WHERE member_id = @Id AND completed_date = @Today",
            new { Id = memberId, Today = todayStr })).ToHashSet();

        var workoutItems = workouts.Select(w => new WorkoutItemDto(
            w.Id, w.DayLabel, w.FocusTitle, w.ExerciseName, w.SetsReps, w.RestSeconds, w.Notes, doneWorkoutIds.Contains(w.Id)
        )).ToList();

        var mealItems = meals.Select(m => new MealItemDto(
            m.Id, m.MealSlot, m.Title, m.ItemsDescription, m.Calories, m.ProteinG, m.CarbsG, m.FatsG, doneMealIds.Contains(m.Id)
        )).ToList();

        var macroTotals = new
        {
            calories = mealItems.Sum(m => m.Calories),
            protein_g = mealItems.Sum(m => m.ProteinG),
            carbs_g = mealItems.Sum(m => m.CarbsG),
            fats_g = mealItems.Sum(m => m.FatsG)
        };

        return new DailyPlansResult(
            todayStr,
            workoutItems.FirstOrDefault()?.FocusTitle ?? "Daily Training",
            workoutItems,
            mealItems,
            macroTotals);
    }

    public async Task<bool> ToggleWorkoutItemAsync(int memberId, int itemId, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        using var conn = _ctx.CreateConnection();
        var existingId = await conn.QueryFirstOrDefaultAsync<int?>(
            "SELECT id FROM workout_completions WHERE member_id = @MemberId AND item_id = @ItemId AND completed_date = @Today",
            new { MemberId = memberId, ItemId = itemId, Today = todayStr });
        if (existingId.HasValue)
        {
            await conn.ExecuteAsync("DELETE FROM workout_completions WHERE id = @Id", new { Id = existingId.Value });
            return false;
        }
        await conn.ExecuteAsync(
            "INSERT INTO workout_completions (member_id, item_id, completed_date, created_at) VALUES (@MemberId, @ItemId, @Today, @Now)",
            new { MemberId = memberId, ItemId = itemId, Today = todayStr, Now = DateHelper.NowIsoLocal() });
        return true;
    }

    public async Task<bool> ToggleMealItemAsync(int memberId, int itemId, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        using var conn = _ctx.CreateConnection();
        var existingId = await conn.QueryFirstOrDefaultAsync<int?>(
            "SELECT id FROM meal_completions WHERE member_id = @MemberId AND item_id = @ItemId AND completed_date = @Today",
            new { MemberId = memberId, ItemId = itemId, Today = todayStr });
        if (existingId.HasValue)
        {
            await conn.ExecuteAsync("DELETE FROM meal_completions WHERE id = @Id", new { Id = existingId.Value });
            return false;
        }
        await conn.ExecuteAsync(
            "INSERT INTO meal_completions (member_id, item_id, completed_date, created_at) VALUES (@MemberId, @ItemId, @Today, @Now)",
            new { MemberId = memberId, ItemId = itemId, Today = todayStr, Now = DateHelper.NowIsoLocal() });
        return true;
    }

    public async Task<object> GetWeeklyGoalDtoAsync(int memberId, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        using var conn = _ctx.CreateConnection();
        var memberEntity = await conn.QueryFirstAsync<Member>(
            "SELECT weekly_workout_target, weekly_goal_note, current_weight_kg, target_weight_kg FROM members WHERE id = @Id",
            new { Id = memberId });
        var weekStart = DateHelper.GetWeekStartDate(todayStr);
        var weekEnd = DateHelper.AddDays(weekStart, 6);
        var weekCount = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*)::int FROM attendance WHERE member_id = @Id AND attendance_date BETWEEN @Start AND @End",
            new { Id = memberId, Start = weekStart, End = weekEnd });
        return new
        {
            weekStart,
            weekEnd,
            targetWorkouts = memberEntity.WeeklyWorkoutTarget > 0 ? memberEntity.WeeklyWorkoutTarget : 5,
            completedWorkouts = weekCount,
            goalNote = string.IsNullOrWhiteSpace(memberEntity.WeeklyGoalNote) ? "Train consistently this week" : memberEntity.WeeklyGoalNote,
            currentWeightKg = memberEntity.CurrentWeightKg,
            targetWeightKg = memberEntity.TargetWeightKg
        };
    }

    public async Task UpdateWeeklyGoalAsync(
        int memberId, int? weeklyWorkoutTarget, string? weeklyGoalNote, double? currentWeightKg, double? targetWeightKg)
    {
        using var conn = _ctx.CreateConnection();
        var current = await conn.QueryFirstOrDefaultAsync<Member>(
            "SELECT weekly_workout_target, weekly_goal_note, current_weight_kg, target_weight_kg FROM members WHERE id = @Id",
            new { Id = memberId }) ?? throw new KeyNotFoundException("Member not found");

        await conn.ExecuteAsync(
            """
            UPDATE members
            SET weekly_workout_target = @Target,
                weekly_goal_note = @Note,
                current_weight_kg = @CurW,
                target_weight_kg = @TarW,
                updated_at = @Now
            WHERE id = @Id
            """,
            new
            {
                Id = memberId,
                Target = weeklyWorkoutTarget ?? current.WeeklyWorkoutTarget,
                Note = weeklyGoalNote is not null ? weeklyGoalNote.Trim() : current.WeeklyGoalNote,
                CurW = currentWeightKg ?? current.CurrentWeightKg,
                TarW = targetWeightKg ?? current.TargetWeightKg,
                Now = DateHelper.NowIsoLocal()
            });
    }

    public async Task<MemberProgressLog> LogProgressAsync(int memberId, double? weightKg, double? waterLiters, string? notes, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        using var conn = _ctx.CreateConnection();
        var id = await conn.ExecuteScalarAsync<int>(
            """
            INSERT INTO member_progress_logs (member_id, log_date, weight_kg, water_liters, notes, created_at)
            VALUES (@MemberId, @Today, @Weight, @Water, @Notes, @Now)
            RETURNING id
            """,
            new
            {
                MemberId = memberId,
                Today = todayStr,
                Weight = weightKg,
                Water = waterLiters,
                Notes = notes?.Trim() ?? "",
                Now = DateHelper.NowIsoLocal()
            });

        if (weightKg.HasValue)
        {
            await conn.ExecuteAsync("UPDATE members SET current_weight_kg = @W WHERE id = @Id",
                new { W = weightKg.Value, Id = memberId });
        }
        return await conn.QueryFirstAsync<MemberProgressLog>("SELECT * FROM member_progress_logs WHERE id = @Id", new { Id = id });
    }

    public async Task<List<MemberProgressLog>> ListProgressAsync(int memberId)
    {
        using var conn = _ctx.CreateConnection();
        return (await conn.QueryAsync<MemberProgressLog>(
            "SELECT * FROM member_progress_logs WHERE member_id = @Id ORDER BY id DESC LIMIT 20",
            new { Id = memberId })).ToList();
    }

    private sealed class CommunityMessageRow : CommunityMessage
    {
        public int LikesCount { get; set; }
    }

    public async Task<List<object>> ListCommunityMessagesAsync(int? viewerMemberId = null)
    {
        using var conn = _ctx.CreateConnection();
        var messages = (await conn.QueryAsync<CommunityMessageRow>(
            """
            SELECT cm.*,
                   COALESCE((SELECT COUNT(*)::int FROM community_likes cl WHERE cl.message_id = cm.id), 0) AS likes_count
            FROM community_messages cm
            ORDER BY cm.id DESC
            LIMIT 50
            """)).ToList();

        var likedSet = viewerMemberId.HasValue
            ? (await conn.QueryAsync<int>(
                "SELECT message_id FROM community_likes WHERE member_id = @Id",
                new { Id = viewerMemberId.Value })).ToHashSet()
            : new HashSet<int>();

        return messages.Select(m => (object)new
        {
            id = m.Id,
            member_id = m.MemberId,
            author_name = m.AuthorName,
            author_role = m.AuthorRole,
            author_badge = m.AuthorBadge,
            category = m.Category,
            message = m.Message,
            created_at = m.CreatedAt,
            likes_count = m.LikesCount,
            liked_by_me = likedSet.Contains(m.Id)
        }).ToList();
    }

    public async Task<CommunityMessage> PostCommunityMessageAsync(
        int? memberId, string authorName, string authorRole, string authorBadge, string category, string message)
    {
        using var conn = _ctx.CreateConnection();
        var id = await conn.ExecuteScalarAsync<int>(
            """
            INSERT INTO community_messages (member_id, author_name, author_role, author_badge, category, message, created_at)
            VALUES (@MemberId, @AuthorName, @AuthorRole, @AuthorBadge, @Category, @Message, @Now)
            RETURNING id
            """,
            new
            {
                MemberId = memberId,
                AuthorName = authorName,
                AuthorRole = authorRole,
                AuthorBadge = authorBadge,
                Category = category,
                Message = message.Trim(),
                Now = DateHelper.NowIsoLocal()
            });
        return await conn.QueryFirstAsync<CommunityMessage>("SELECT * FROM community_messages WHERE id = @Id", new { Id = id });
    }

    public async Task<bool> ToggleCommunityLikeAsync(int messageId, int memberId)
    {
        using var conn = _ctx.CreateConnection();
        var exists = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*)::int FROM community_likes WHERE message_id = @MsgId AND member_id = @MemberId",
            new { MsgId = messageId, MemberId = memberId }) > 0;
        if (exists)
        {
            await conn.ExecuteAsync(
                "DELETE FROM community_likes WHERE message_id = @MsgId AND member_id = @MemberId",
                new { MsgId = messageId, MemberId = memberId });
            return false;
        }
        await conn.ExecuteAsync(
            "INSERT INTO community_likes (message_id, member_id) VALUES (@MsgId, @MemberId)",
            new { MsgId = messageId, MemberId = memberId });
        return true;
    }

    public async Task<List<MemberQuery>> ListMemberQueriesAsync(int memberId)
    {
        using var conn = _ctx.CreateConnection();
        return (await conn.QueryAsync<MemberQuery>(
            "SELECT * FROM member_queries WHERE member_id = @Id ORDER BY id DESC LIMIT 30",
            new { Id = memberId })).ToList();
    }

    public async Task<MemberQuery> CreateMemberQueryAsync(int memberId, string subject, string category, string message)
    {
        using var conn = _ctx.CreateConnection();
        var id = await conn.ExecuteScalarAsync<int>(
            """
            INSERT INTO member_queries (member_id, subject, category, message, status, admin_reply, created_at)
            VALUES (@MemberId, @Subject, @Category, @Message, 'open', '', @Now)
            RETURNING id
            """,
            new { MemberId = memberId, Subject = subject.Trim(), Category = category, Message = message.Trim(), Now = DateHelper.NowIsoLocal() });
        return await conn.QueryFirstAsync<MemberQuery>("SELECT * FROM member_queries WHERE id = @Id", new { Id = id });
    }

    public async Task<List<dynamic>> ListAllQueriesAdminAsync()
    {
        using var conn = _ctx.CreateConnection();
        var rows = await conn.QueryAsync(
            """
            SELECT q.*, m.full_name, m.member_code, m.phone
            FROM member_queries q
            JOIN members m ON m.id = q.member_id
            ORDER BY CASE WHEN q.status = 'open' THEN 0 ELSE 1 END, q.id DESC
            LIMIT 100
            """);
        return rows.ToList();
    }

    public async Task<(MemberQuery Query, Member Member)> ReplyMemberQueryAsync(int queryId, string reply, string status = "replied")
    {
        using var conn = _ctx.CreateConnection();
        var q = await conn.QueryFirstOrDefaultAsync<MemberQuery>("SELECT * FROM member_queries WHERE id = @Id", new { Id = queryId })
            ?? throw new KeyNotFoundException("Query not found");

        var now = DateHelper.NowIsoLocal();
        await conn.ExecuteAsync(
            "UPDATE member_queries SET admin_reply = @Reply, status = @Status, replied_at = @Now WHERE id = @Id",
            new { Reply = reply.Trim(), Status = status, Now = now, Id = queryId });

        var updated = await conn.QueryFirstAsync<MemberQuery>("SELECT * FROM member_queries WHERE id = @Id", new { Id = queryId });
        var member = await conn.QueryFirstAsync<Member>("SELECT * FROM members WHERE id = @Id", new { Id = q.MemberId });
        return (updated, member);
    }
}
