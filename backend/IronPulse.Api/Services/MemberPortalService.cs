using IronPulse.Api.Models;
using IronPulse.Api.Repositories;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public class MemberPortalService : IMemberPortalService
{
    private readonly IMemberRepository _memberRepo;
    private readonly IAttendanceRepository _attendanceRepo;
    private readonly IAnnouncementRepository _announcementRepo;
    private readonly IWorkoutPlanRepository _workoutRepo;
    private readonly IMealPlanRepository _mealRepo;
    private readonly IProgressLogRepository _progressRepo;
    private readonly ICommunityRepository _communityRepo;
    private readonly IMemberQueryRepository _queryRepo;
    private readonly ISettingsService _settings;
    private readonly IMemberService _members;
    private readonly IAttendanceService _attendance;

    public MemberPortalService(
        IMemberRepository memberRepo,
        IAttendanceRepository attendanceRepo,
        IAnnouncementRepository announcementRepo,
        IWorkoutPlanRepository workoutRepo,
        IMealPlanRepository mealRepo,
        IProgressLogRepository progressRepo,
        ICommunityRepository communityRepo,
        IMemberQueryRepository queryRepo,
        ISettingsService settings,
        IMemberService members,
        IAttendanceService attendance)
    {
        _memberRepo = memberRepo;
        _attendanceRepo = attendanceRepo;
        _announcementRepo = announcementRepo;
        _workoutRepo = workoutRepo;
        _mealRepo = mealRepo;
        _progressRepo = progressRepo;
        _communityRepo = communityRepo;
        _queryRepo = queryRepo;
        _settings = settings;
        _members = members;
        _attendance = attendance;
    }

    public async Task<Member?> AuthenticateMemberAsync(string identifier, string pin)
    {
        var trimmed = identifier.Trim();
        var normalized = DateHelper.NormalizePhone(trimmed);
        var member = await _memberRepo.FindByIdentifierAsync(trimmed, normalized);

        if (member is null || member.Status == "inactive") return null;

        var validPin = !string.IsNullOrEmpty(member.PinHash)
            ? BCrypt.Net.BCrypt.Verify(pin, member.PinHash)
            : pin == "1234";

        if (!validPin) return null;

        if (string.IsNullOrEmpty(member.PinHash))
        {
            await _memberRepo.UpdatePinAsync(member.Id, BCrypt.Net.BCrypt.HashPassword("1234", 8), DateHelper.NowIsoLocal());
        }
        return member;
    }

    public async Task UpdateMemberPinAsync(int memberId, string currentPin, string newPin)
    {
        var member = await _memberRepo.GetByIdAsync(memberId)
            ?? throw new KeyNotFoundException("Member not found");

        var matches = !string.IsNullOrEmpty(member.PinHash)
            ? BCrypt.Net.BCrypt.Verify(currentPin, member.PinHash)
            : currentPin == "1234";
        if (!matches) throw new InvalidOperationException("Current PIN is incorrect");

        await _memberRepo.UpdatePinAsync(
            memberId, BCrypt.Net.BCrypt.HashPassword(newPin, 8), DateHelper.NowIsoLocal());
    }

    public async Task<object> GetOverviewAsync(int memberId, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        var memberDto = await _members.GetMemberByIdAsync(memberId, todayStr)
            ?? throw new KeyNotFoundException("Member not found");
        var memberEntity = await _memberRepo.GetByIdAsync(memberId)
            ?? throw new KeyNotFoundException("Member not found");
        var cfg = await _settings.GetSettingsAsync();

        var weekStart = DateHelper.GetWeekStartDate(todayStr);
        var weekEnd = DateHelper.AddDays(weekStart, 6);
        var weekCount = await _attendanceRepo.CountForMemberInRangeAsync(memberId, weekStart, weekEnd);
        var todayRecord = await _attendanceRepo.GetByMemberAndDateAsync(memberId, todayStr);
        var motivation = await _attendance.PickDailyMotivationAsync(
            memberDto.Id, memberDto.FullName, memberDto.Goal, memberDto.CurrentStreak, todayStr);

        var announcements = (await _announcementRepo.ListSentAsync(5))
            .Select(a => new
            {
                id = a.Id,
                title = a.Title,
                message = a.Message,
                audience = a.Audience,
                sent_at = a.SentAt,
                created_at = a.CreatedAt
            }).ToList();

        var payments = (await _memberRepo.ListPaymentsByMemberAsync(memberId, 10))
            .Select(p => new
            {
                id = p.Id,
                amount = p.Amount,
                payment_method = p.PaymentMethod,
                period_start = p.PeriodStart,
                period_end = p.PeriodEnd,
                paid_at = p.PaidAt,
                plan_name = p.PlanName
            }).ToList();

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

        var rows = await _attendanceRepo.ListByMemberAsync(memberId, 60);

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

    public async Task<DailyPlansResult> GetDailyPlansAsync(int memberId, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();

        var workouts = await _workoutRepo.ListItemsForMemberAsync(memberId);
        var doneWorkoutIds = await _workoutRepo.GetCompletedItemIdsAsync(memberId, todayStr);

        var meals = await _mealRepo.ListItemsForMemberAsync(memberId);
        var doneMealIds = await _mealRepo.GetCompletedItemIdsAsync(memberId, todayStr);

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

    public Task<bool> ToggleWorkoutItemAsync(int memberId, int itemId, string? todayStr = null)
        => _workoutRepo.ToggleCompletionAsync(memberId, itemId, todayStr ?? DateHelper.ToDateString(), DateHelper.NowIsoLocal());

    public Task<bool> ToggleMealItemAsync(int memberId, int itemId, string? todayStr = null)
        => _mealRepo.ToggleCompletionAsync(memberId, itemId, todayStr ?? DateHelper.ToDateString(), DateHelper.NowIsoLocal());

    public async Task<object> GetWeeklyGoalDtoAsync(int memberId, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        var memberEntity = await _memberRepo.GetByIdAsync(memberId)
            ?? throw new KeyNotFoundException("Member not found");
        var weekStart = DateHelper.GetWeekStartDate(todayStr);
        var weekEnd = DateHelper.AddDays(weekStart, 6);
        var weekCount = await _attendanceRepo.CountForMemberInRangeAsync(memberId, weekStart, weekEnd);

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
        var current = await _memberRepo.GetByIdAsync(memberId)
            ?? throw new KeyNotFoundException("Member not found");

        await _memberRepo.UpdateWeeklyGoalAsync(
            memberId,
            weeklyWorkoutTarget ?? current.WeeklyWorkoutTarget,
            weeklyGoalNote is not null ? weeklyGoalNote.Trim() : current.WeeklyGoalNote,
            currentWeightKg ?? current.CurrentWeightKg,
            targetWeightKg ?? current.TargetWeightKg,
            DateHelper.NowIsoLocal());
    }

    public async Task<MemberProgressLog> LogProgressAsync(
        int memberId, double? weightKg, double? waterLiters, string? notes, string? todayStr = null)
    {
        todayStr ??= DateHelper.ToDateString();
        var log = await _progressRepo.InsertAsync(
            memberId, todayStr, weightKg, waterLiters, notes?.Trim() ?? "", DateHelper.NowIsoLocal());

        if (weightKg.HasValue)
        {
            await _memberRepo.UpdateCurrentWeightAsync(memberId, weightKg.Value);
        }
        return log;
    }

    public Task<List<MemberProgressLog>> ListProgressAsync(int memberId)
        => _progressRepo.ListByMemberAsync(memberId, 20);

    public async Task<List<object>> ListCommunityMessagesAsync(int? viewerMemberId = null)
    {
        var messages = await _communityRepo.ListMessagesWithLikesAsync(50);
        var likedSet = viewerMemberId.HasValue
            ? await _communityRepo.GetLikedMessageIdsAsync(viewerMemberId.Value)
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

    public Task<CommunityMessage> PostCommunityMessageAsync(
        int? memberId, string authorName, string authorRole, string authorBadge, string category, string message)
        => _communityRepo.InsertMessageAsync(
            memberId, authorName, authorRole, authorBadge, category, message.Trim(), DateHelper.NowIsoLocal());

    public Task<bool> DeleteCommunityMessageAsync(int id)
        => _communityRepo.DeleteByIdAsync(id);

    public Task<bool> ToggleCommunityLikeAsync(int messageId, int memberId)
        => _communityRepo.ToggleLikeAsync(messageId, memberId);

    public Task<List<MemberQuery>> ListMemberQueriesAsync(int memberId)
        => _queryRepo.ListByMemberAsync(memberId, 30);

    public Task<MemberQuery> CreateMemberQueryAsync(int memberId, string subject, string category, string message)
        => _queryRepo.InsertAsync(memberId, subject.Trim(), category, message.Trim(), DateHelper.NowIsoLocal());

    public Task<List<AdminMemberQueryView>> ListAllQueriesAdminAsync()
        => _queryRepo.ListAllWithMemberAsync(100);

    public async Task<(MemberQuery Query, Member Member)> ReplyMemberQueryAsync(
        int queryId, string reply, string status = "replied")
    {
        var q = await _queryRepo.GetByIdAsync(queryId)
            ?? throw new KeyNotFoundException("Query not found");

        var updated = await _queryRepo.UpdateReplyAsync(queryId, reply.Trim(), status, DateHelper.NowIsoLocal());
        var member = await _memberRepo.GetByIdAsync(q.MemberId)
            ?? throw new KeyNotFoundException("Member not found");
        return (updated, member);
    }
}
