using System.Globalization;
using System.Text.Json.Serialization;
using IronPulse.Api.Models;
using IronPulse.Api.Repositories;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public class HistoryService : IHistoryService
{
    private readonly IWorkoutPlanRepository _workoutRepo;
    private readonly IMealPlanRepository _mealRepo;
    private readonly IAttendanceRepository _attendanceRepo;
    private readonly IProgressLogRepository _progressRepo;
    private readonly IMemberService _members;

    public HistoryService(
        IWorkoutPlanRepository workoutRepo,
        IMealPlanRepository mealRepo,
        IAttendanceRepository attendanceRepo,
        IProgressLogRepository progressRepo,
        IMemberService members)
    {
        _workoutRepo = workoutRepo;
        _mealRepo = mealRepo;
        _attendanceRepo = attendanceRepo;
        _progressRepo = progressRepo;
        _members = members;
    }

    public static (string FromDate, string ToDate, int Days) ResolveDateRange(
        string? fromDate, string? toDate, int days = 30)
    {
        var clampedDays = Math.Clamp(days <= 0 ? 30 : days, 1, 365);
        var today = DateHelper.ToDateString();

        var to = !string.IsNullOrWhiteSpace(toDate) &&
                 DateOnly.TryParseExact(toDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            ? toDate.Trim()
            : today;

        var from = !string.IsNullOrWhiteSpace(fromDate) &&
                   DateOnly.TryParseExact(fromDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            ? fromDate.Trim()
            : DateHelper.AddDays(to, -(clampedDays - 1));

        if (string.CompareOrdinal(from, to) > 0)
        {
            (from, to) = (to, from);
        }

        return (from, to, clampedDays);
    }

    public static string NormalizeLogDate(string? dateStr)
    {
        if (string.IsNullOrWhiteSpace(dateStr))
            return DateHelper.ToDateString();
        var trimmed = dateStr.Trim();
        if (!DateOnly.TryParseExact(trimmed, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            throw new HttpStatusException(400, "Date must be in YYYY-MM-DD format");
        return trimmed;
    }

    public Task<WorkoutLog> LogWorkoutAsync(
        int memberId,
        string? logDate,
        string exerciseName,
        string? category,
        string? setsReps,
        double? weightKg,
        int? durationMinutes,
        int? caloriesBurned,
        string? notes)
    {
        if (string.IsNullOrWhiteSpace(exerciseName))
            throw new HttpStatusException(400, "Exercise name is required");

        var date = NormalizeLogDate(logDate);
        var cat = string.IsNullOrWhiteSpace(category) ? "strength" : category.Trim().ToLowerInvariant();
        return _workoutRepo.InsertCustomLogAsync(
            memberId,
            date,
            exerciseName.Trim(),
            cat,
            setsReps?.Trim() ?? "",
            weightKg,
            durationMinutes,
            caloriesBurned,
            notes?.Trim() ?? "",
            DateHelper.NowIsoLocal());
    }

    public Task<bool> DeleteWorkoutLogAsync(int memberId, int logId)
        => _workoutRepo.DeleteCustomLogAsync(memberId, logId);

    public Task<DietLog> LogDietAsync(
        int memberId,
        string? logDate,
        string? mealSlot,
        string foodName,
        int calories,
        int proteinG,
        int carbsG,
        int fatsG,
        string? notes)
    {
        if (string.IsNullOrWhiteSpace(foodName))
            throw new HttpStatusException(400, "Food or meal name is required");
        if (calories < 0 || proteinG < 0 || carbsG < 0 || fatsG < 0)
            throw new HttpStatusException(400, "Calories and macros cannot be negative");

        var date = NormalizeLogDate(logDate);
        var slot = string.IsNullOrWhiteSpace(mealSlot) ? "Snack" : mealSlot.Trim();
        return _mealRepo.InsertCustomLogAsync(
            memberId,
            date,
            slot,
            foodName.Trim(),
            calories,
            proteinG,
            carbsG,
            fatsG,
            notes?.Trim() ?? "",
            DateHelper.NowIsoLocal());
    }

    public Task<bool> DeleteDietLogAsync(int memberId, int logId)
        => _mealRepo.DeleteCustomLogAsync(memberId, logId);

    public async Task<object> GetMemberWorkoutHistoryAsync(
        int memberId, string? fromDate = null, string? toDate = null, int days = 30)
    {
        var (from, to, clampedDays) = ResolveDateRange(fromDate, toDate, days);
        var ids = new[] { memberId };

        var completions = await _workoutRepo.ListCompletionsInRangeAsync(ids, from, to);
        var customLogs = await _workoutRepo.ListCustomLogsInRangeAsync(ids, from, to);
        var attendanceRows = await _attendanceRepo.ListByMemberInRangeAsync(memberId, from, to);

        var allDates = completions.Select(c => c.CompletedDate)
            .Concat(customLogs.Select(l => l.LogDate))
            .Concat(attendanceRows.Select(a => a.AttendanceDate))
            .Distinct()
            .OrderByDescending(d => d)
            .ToList();

        var compByDate = completions.GroupBy(c => c.CompletedDate).ToDictionary(g => g.Key, g => g.ToList());
        var logsByDate = customLogs.GroupBy(l => l.LogDate).ToDictionary(g => g.Key, g => g.ToList());
        var attByDate = attendanceRows.ToDictionary(a => a.AttendanceDate, a => a);

        int totalGymMinutes = 0;
        var daysList = allDates.Select(date =>
        {
            compByDate.TryGetValue(date, out var dayPlan);
            logsByDate.TryGetValue(date, out var dayCustom);
            attByDate.TryGetValue(date, out var dayAtt);

            var gymMinutes = dayAtt is not null
                ? DateHelper.ComputeDurationMinutes(dayAtt.CheckInTime, dayAtt.CheckOutTime)
                : null;
            if (gymMinutes.HasValue) totalGymMinutes += gymMinutes.Value;

            var customMinutes = dayCustom?.Sum(x => x.DurationMinutes ?? 0) ?? 0;
            var caloriesBurned = dayCustom?.Sum(x => x.CaloriesBurned ?? 0) ?? 0;

            return new
            {
                date,
                attendance = dayAtt is null ? null : new
                {
                    id = dayAtt.Id,
                    check_in_time = dayAtt.CheckInTime,
                    check_out_time = dayAtt.CheckOutTime,
                    source = dayAtt.Source,
                    duration_minutes = gymMinutes
                },
                completedPlanItems = (dayPlan ?? []).Select(p => new
                {
                    id = p.Id,
                    item_id = p.ItemId,
                    exercise_name = p.ExerciseName,
                    focus_title = p.FocusTitle,
                    sets_reps = p.SetsReps,
                    rest_seconds = p.RestSeconds,
                    completed_at = p.CreatedAt
                }).ToList(),
                customLogs = dayCustom ?? [],
                totalExercises = (dayPlan?.Count ?? 0) + (dayCustom?.Count ?? 0),
                totalDurationMinutes = (gymMinutes ?? 0) + customMinutes,
                totalCaloriesBurned = caloriesBurned
            };
        }).ToList();

        var streak = await _members.ComputeStreakAsync(memberId, to);

        return new
        {
            summary = new
            {
                fromDate = from,
                toDate = to,
                days = clampedDays,
                currentStreak = streak,
                totalDaysTrained = allDates.Count,
                totalExercisesCompleted = completions.Count + customLogs.Count,
                planCompletionsCount = completions.Count,
                customLogsCount = customLogs.Count,
                totalGymMinutes,
                totalCustomMinutes = customLogs.Sum(l => l.DurationMinutes ?? 0),
                totalCaloriesBurned = customLogs.Sum(l => l.CaloriesBurned ?? 0)
            },
            daysHistory = daysList
        };
    }

    public async Task<object> GetMemberDietHistoryAsync(
        int memberId, string? fromDate = null, string? toDate = null, int days = 30)
    {
        var (from, to, clampedDays) = ResolveDateRange(fromDate, toDate, days);
        var ids = new[] { memberId };

        var activePlanMeals = await _mealRepo.ListItemsForMemberAsync(memberId);
        int targetCalories = activePlanMeals.Sum(m => m.Calories);
        int targetProtein = activePlanMeals.Sum(m => m.ProteinG);
        int targetCarbs = activePlanMeals.Sum(m => m.CarbsG);
        int targetFats = activePlanMeals.Sum(m => m.FatsG);

        var completions = await _mealRepo.ListCompletionsInRangeAsync(ids, from, to);
        var customLogs = await _mealRepo.ListCustomLogsInRangeAsync(ids, from, to);
        var progressRows = await _progressRepo.ListByMemberInRangeAsync(memberId, from, to);

        var allDates = completions.Select(c => c.CompletedDate)
            .Concat(customLogs.Select(l => l.LogDate))
            .Distinct()
            .OrderByDescending(d => d)
            .ToList();

        var compByDate = completions.GroupBy(c => c.CompletedDate).ToDictionary(g => g.Key, g => g.ToList());
        var logsByDate = customLogs.GroupBy(l => l.LogDate).ToDictionary(g => g.Key, g => g.ToList());
        var waterByDate = progressRows
            .Where(p => p.WaterLiters.HasValue)
            .GroupBy(p => p.LogDate)
            .ToDictionary(g => g.Key, g => g.Max(x => x.WaterLiters!.Value));

        int totalCalAll = 0, totalProtAll = 0, totalCarbsAll = 0, totalFatsAll = 0;

        var daysList = allDates.Select(date =>
        {
            compByDate.TryGetValue(date, out var dayPlan);
            logsByDate.TryGetValue(date, out var dayCustom);

            int dayCal = (dayPlan?.Sum(x => x.Calories) ?? 0) + (dayCustom?.Sum(x => x.Calories) ?? 0);
            int dayProt = (dayPlan?.Sum(x => x.ProteinG) ?? 0) + (dayCustom?.Sum(x => x.ProteinG) ?? 0);
            int dayCarbs = (dayPlan?.Sum(x => x.CarbsG) ?? 0) + (dayCustom?.Sum(x => x.CarbsG) ?? 0);
            int dayFats = (dayPlan?.Sum(x => x.FatsG) ?? 0) + (dayCustom?.Sum(x => x.FatsG) ?? 0);

            totalCalAll += dayCal;
            totalProtAll += dayProt;
            totalCarbsAll += dayCarbs;
            totalFatsAll += dayFats;

            waterByDate.TryGetValue(date, out var waterVal);
            bool hasWater = waterByDate.ContainsKey(date);

            return new
            {
                date,
                totalCalories = dayCal,
                totalProteinG = dayProt,
                totalCarbsG = dayCarbs,
                totalFatsG = dayFats,
                targetCalories,
                targetProteinG = targetProtein,
                targetCarbsG = targetCarbs,
                targetFatsG = targetFats,
                waterLiters = hasWater ? (double?)waterVal : null,
                completedPlanMeals = (dayPlan ?? []).Select(m => new
                {
                    id = m.Id,
                    item_id = m.ItemId,
                    meal_slot = m.MealSlot,
                    title = m.Title,
                    items_description = m.ItemsDescription,
                    calories = m.Calories,
                    protein_g = m.ProteinG,
                    carbs_g = m.CarbsG,
                    fats_g = m.FatsG,
                    completed_at = m.CreatedAt
                }).ToList(),
                customLogs = dayCustom ?? [],
                totalMealsCount = (dayPlan?.Count ?? 0) + (dayCustom?.Count ?? 0)
            };
        }).ToList();

        int dayCount = allDates.Count;
        var waterDays = waterByDate.Values.ToList();

        return new
        {
            summary = new
            {
                fromDate = from,
                toDate = to,
                days = clampedDays,
                totalDaysLogged = dayCount,
                totalMealsLogged = completions.Count + customLogs.Count,
                planMealsCount = completions.Count,
                customLogsCount = customLogs.Count,
                avgDailyCalories = dayCount > 0 ? (int)Math.Round((double)totalCalAll / dayCount) : 0,
                avgDailyProteinG = dayCount > 0 ? (int)Math.Round((double)totalProtAll / dayCount) : 0,
                avgDailyCarbsG = dayCount > 0 ? (int)Math.Round((double)totalCarbsAll / dayCount) : 0,
                avgDailyFatsG = dayCount > 0 ? (int)Math.Round((double)totalFatsAll / dayCount) : 0,
                targetDailyCalories = targetCalories,
                targetDailyProteinG = targetProtein,
                avgWaterLiters = waterDays.Count > 0 ? Math.Round(waterDays.Average(), 1) : (double?)null
            },
            daysHistory = daysList
        };
    }

    private sealed class AdminActivityItem
    {
        public string Id { get; set; } = string.Empty;
        [JsonPropertyName("member_id")] public int MemberId { get; set; }
        [JsonPropertyName("member_code")] public string MemberCode { get; set; } = string.Empty;
        [JsonPropertyName("full_name")] public string FullName { get; set; } = string.Empty;
        [JsonPropertyName("activity_type")] public string ActivityType { get; set; } = string.Empty;
        [JsonPropertyName("source_kind")] public string SourceKind { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public int? Calories { get; set; }
        [JsonPropertyName("protein_g")] public int? ProteinG { get; set; }
        [JsonPropertyName("carbs_g")] public int? CarbsG { get; set; }
        [JsonPropertyName("fats_g")] public int? FatsG { get; set; }
        [JsonPropertyName("duration_minutes")] public int? DurationMinutes { get; set; }
        public string Timestamp { get; set; } = string.Empty;
    }

    public async Task<object> GetAllUsersHistoryAdminAsync(
        int? memberId = null,
        string? type = "all",
        string? fromDate = null,
        string? toDate = null,
        int days = 30,
        string? search = null)
    {
        var (from, to, clampedDays) = ResolveDateRange(fromDate, toDate, days);
        var members = await _members.ListMembersAsync(search: search, todayStr: to);
        if (memberId.HasValue && memberId.Value > 0)
        {
            members = members.Where(m => m.Id == memberId.Value).ToList();
        }

        var memberMap = members.ToDictionary(m => m.Id, m => m);
        var memberIds = memberMap.Keys.ToArray();

        if (memberIds.Length == 0)
        {
            return new
            {
                summary = new
                {
                    fromDate = from,
                    toDate = to,
                    days = clampedDays,
                    totalMembersTracked = 0,
                    totalWorkoutsLogged = 0,
                    totalMealsLogged = 0,
                    totalCheckIns = 0
                },
                memberSummaries = Array.Empty<object>(),
                activityFeed = Array.Empty<object>()
            };
        }

        var workoutCompletions = await _workoutRepo.ListCompletionsInRangeAsync(memberIds, from, to);
        var workoutLogs = await _workoutRepo.ListCustomLogsInRangeAsync(memberIds, from, to);
        var mealCompletions = await _mealRepo.ListCompletionsInRangeAsync(memberIds, from, to);
        var dietLogs = await _mealRepo.ListCustomLogsInRangeAsync(memberIds, from, to);
        var attendances = await _attendanceRepo.ListByMembersInRangeAsync(memberIds, from, to);

        var wcByMember = workoutCompletions.GroupBy(x => x.MemberId).ToDictionary(g => g.Key, g => g.ToList());
        var wlByMember = workoutLogs.GroupBy(x => x.MemberId).ToDictionary(g => g.Key, g => g.ToList());
        var mcByMember = mealCompletions.GroupBy(x => x.MemberId).ToDictionary(g => g.Key, g => g.ToList());
        var dlByMember = dietLogs.GroupBy(x => x.MemberId).ToDictionary(g => g.Key, g => g.ToList());
        var attByMember = attendances.GroupBy(x => x.MemberId).ToDictionary(g => g.Key, g => g.ToList());

        var memberSummaries = members.Select(m =>
        {
            wcByMember.TryGetValue(m.Id, out var wc);
            wlByMember.TryGetValue(m.Id, out var wl);
            mcByMember.TryGetValue(m.Id, out var mc);
            dlByMember.TryGetValue(m.Id, out var dl);
            attByMember.TryGetValue(m.Id, out var att);

            int workoutsCount = (wc?.Count ?? 0) + (wl?.Count ?? 0);
            int mealsCount = (mc?.Count ?? 0) + (dl?.Count ?? 0);
            int checkinsCount = att?.Count ?? 0;

            var dietDates = (mc?.Select(x => x.CompletedDate) ?? [])
                .Concat(dl?.Select(x => x.LogDate) ?? [])
                .Distinct()
                .Count();
            int totalCal = (mc?.Sum(x => x.Calories) ?? 0) + (dl?.Sum(x => x.Calories) ?? 0);
            int totalProt = (mc?.Sum(x => x.ProteinG) ?? 0) + (dl?.Sum(x => x.ProteinG) ?? 0);

            var lastActive = (wc?.Select(x => x.CompletedDate) ?? [])
                .Concat(wl?.Select(x => x.LogDate) ?? [])
                .Concat(mc?.Select(x => x.CompletedDate) ?? [])
                .Concat(dl?.Select(x => x.LogDate) ?? [])
                .Concat(att?.Select(x => x.AttendanceDate) ?? [])
                .OrderByDescending(d => d)
                .FirstOrDefault();

            return new
            {
                member_id = m.Id,
                member_code = m.MemberCode,
                full_name = m.FullName,
                goal = m.Goal,
                computed_status = m.ComputedStatus,
                current_streak = m.CurrentStreak,
                checkins_count = checkinsCount,
                workouts_completed = workoutsCount,
                meals_logged = mealsCount,
                total_calories = totalCal,
                avg_daily_calories = dietDates > 0 ? (int)Math.Round((double)totalCal / dietDates) : 0,
                avg_daily_protein_g = dietDates > 0 ? (int)Math.Round((double)totalProt / dietDates) : 0,
                last_active_date = lastActive
            };
        })
        .OrderByDescending(x => x.workouts_completed + x.meals_logged + x.checkins_count)
        .ThenBy(x => x.full_name)
        .ToList();

        var feed = new List<AdminActivityItem>();
        var filterType = string.IsNullOrWhiteSpace(type) ? "all" : type.Trim().ToLowerInvariant();

        if (filterType is "all" or "workout")
        {
            foreach (var wc in workoutCompletions)
            {
                if (!memberMap.TryGetValue(wc.MemberId, out var m)) continue;
                feed.Add(new AdminActivityItem
                {
                    Id = $"wc-{wc.Id}",
                    MemberId = m.Id,
                    MemberCode = m.MemberCode,
                    FullName = m.FullName,
                    ActivityType = "workout",
                    SourceKind = "plan",
                    Date = wc.CompletedDate,
                    Title = wc.ExerciseName,
                    Subtitle = $"{wc.FocusTitle} • {wc.SetsReps}",
                    Timestamp = string.IsNullOrEmpty(wc.CreatedAt) ? $"{wc.CompletedDate}T12:00:00" : wc.CreatedAt
                });
            }

            foreach (var wl in workoutLogs)
            {
                if (!memberMap.TryGetValue(wl.MemberId, out var m)) continue;
                var parts = new List<string> { wl.Category.ToUpperInvariant() };
                if (!string.IsNullOrWhiteSpace(wl.SetsReps)) parts.Add(wl.SetsReps);
                if (wl.WeightKg.HasValue) parts.Add($"{wl.WeightKg.Value} kg");
                if (!string.IsNullOrWhiteSpace(wl.Notes)) parts.Add(wl.Notes);

                feed.Add(new AdminActivityItem
                {
                    Id = $"wl-{wl.Id}",
                    MemberId = m.Id,
                    MemberCode = m.MemberCode,
                    FullName = m.FullName,
                    ActivityType = "workout",
                    SourceKind = "custom",
                    Date = wl.LogDate,
                    Title = wl.ExerciseName,
                    Subtitle = string.Join(" • ", parts),
                    Calories = wl.CaloriesBurned,
                    DurationMinutes = wl.DurationMinutes,
                    Timestamp = string.IsNullOrEmpty(wl.CreatedAt) ? $"{wl.LogDate}T12:00:00" : wl.CreatedAt
                });
            }
        }

        if (filterType is "all" or "diet")
        {
            foreach (var mc in mealCompletions)
            {
                if (!memberMap.TryGetValue(mc.MemberId, out var m)) continue;
                feed.Add(new AdminActivityItem
                {
                    Id = $"mc-{mc.Id}",
                    MemberId = m.Id,
                    MemberCode = m.MemberCode,
                    FullName = m.FullName,
                    ActivityType = "diet",
                    SourceKind = "plan",
                    Date = mc.CompletedDate,
                    Title = $"{mc.MealSlot}: {mc.Title}",
                    Subtitle = mc.ItemsDescription,
                    Calories = mc.Calories,
                    ProteinG = mc.ProteinG,
                    CarbsG = mc.CarbsG,
                    FatsG = mc.FatsG,
                    Timestamp = string.IsNullOrEmpty(mc.CreatedAt) ? $"{mc.CompletedDate}T12:00:00" : mc.CreatedAt
                });
            }

            foreach (var dl in dietLogs)
            {
                if (!memberMap.TryGetValue(dl.MemberId, out var m)) continue;
                feed.Add(new AdminActivityItem
                {
                    Id = $"dl-{dl.Id}",
                    MemberId = m.Id,
                    MemberCode = m.MemberCode,
                    FullName = m.FullName,
                    ActivityType = "diet",
                    SourceKind = "custom",
                    Date = dl.LogDate,
                    Title = $"{dl.MealSlot}: {dl.FoodName}",
                    Subtitle = string.IsNullOrWhiteSpace(dl.Notes) ? "Logged meal" : dl.Notes,
                    Calories = dl.Calories,
                    ProteinG = dl.ProteinG,
                    CarbsG = dl.CarbsG,
                    FatsG = dl.FatsG,
                    Timestamp = string.IsNullOrEmpty(dl.CreatedAt) ? $"{dl.LogDate}T12:00:00" : dl.CreatedAt
                });
            }
        }

        if (filterType is "all" or "attendance")
        {
            foreach (var a in attendances)
            {
                if (!memberMap.TryGetValue(a.MemberId, out var m)) continue;
                var dur = DateHelper.ComputeDurationMinutes(a.CheckInTime, a.CheckOutTime);
                var inTime = a.CheckInTime.Length >= 16 ? a.CheckInTime[11..16] : a.CheckInTime;
                var outTime = a.CheckOutTime is { Length: >= 16 } ? $" → {a.CheckOutTime[11..16]}" : " (active)";

                feed.Add(new AdminActivityItem
                {
                    Id = $"att-{a.Id}",
                    MemberId = m.Id,
                    MemberCode = m.MemberCode,
                    FullName = m.FullName,
                    ActivityType = "attendance",
                    SourceKind = a.Source,
                    Date = a.AttendanceDate,
                    Title = $"Gym Check-In ({a.Source})",
                    Subtitle = $"In {inTime}{outTime}",
                    DurationMinutes = dur,
                    Timestamp = string.IsNullOrEmpty(a.CreatedAt) ? a.CheckInTime : a.CreatedAt
                });
            }
        }

        var orderedFeed = feed
            .OrderByDescending(f => f.Date)
            .ThenByDescending(f => f.Timestamp)
            .Take(200)
            .ToList();

        int trackedCount = memberSummaries.Count(s =>
            s.workouts_completed > 0 || s.meals_logged > 0 || s.checkins_count > 0);

        return new
        {
            summary = new
            {
                fromDate = from,
                toDate = to,
                days = clampedDays,
                totalMembersTracked = trackedCount,
                totalWorkoutsLogged = workoutCompletions.Count + workoutLogs.Count,
                totalMealsLogged = mealCompletions.Count + dietLogs.Count,
                totalCheckIns = attendances.Count
            },
            memberSummaries,
            activityFeed = orderedFeed
        };
    }

    public async Task<object> GetSingleMemberFullHistoryAdminAsync(
        int memberId, string? fromDate = null, string? toDate = null, int days = 30)
    {
        var member = await _members.GetMemberByIdAsync(memberId)
            ?? throw new KeyNotFoundException("Member not found");

        var workoutHistory = await GetMemberWorkoutHistoryAsync(memberId, fromDate, toDate, days);
        var dietHistory = await GetMemberDietHistoryAsync(memberId, fromDate, toDate, days);
        var progressLogs = await _progressRepo.ListByMemberAsync(memberId, 30);

        return new
        {
            member,
            workoutHistory,
            dietHistory,
            progressLogs
        };
    }
}
