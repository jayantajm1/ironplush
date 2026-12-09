using IronPulse.Api.Data;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class WorkoutPlanRepository : CrudRepository<WorkoutLog>, IWorkoutPlanRepository
{
    public WorkoutPlanRepository(IDapperContext context) : base(context) { }

    protected override string TableName => "workout_logs";

    public async Task<List<WorkoutPlanItem>> ListItemsForMemberAsync(int memberId)
    {
        var custom = await QueryListAsync<WorkoutPlanItem>(
            "SELECT * FROM workout_plan_items WHERE member_id = @Id ORDER BY sort_order ASC, id ASC",
            new { Id = memberId });

        if (custom.Count > 0) return custom;

        return await QueryListAsync<WorkoutPlanItem>(
            "SELECT * FROM workout_plan_items WHERE member_id IS NULL ORDER BY sort_order ASC, id ASC");
    }

    public async Task<HashSet<int>> GetCompletedItemIdsAsync(int memberId, string dateStr)
    {
        var ids = await QueryListAsync<int>(
            "SELECT item_id FROM workout_completions WHERE member_id = @Id AND completed_date = @DateStr",
            new { Id = memberId, DateStr = dateStr });
        return ids.ToHashSet();
    }

    public async Task<bool> ToggleCompletionAsync(int memberId, int itemId, string dateStr, string nowIso)
    {
        var existingId = await QueryFirstOrDefaultAsync<int?>(
            "SELECT id FROM workout_completions WHERE member_id = @MemberId AND item_id = @ItemId AND completed_date = @DateStr",
            new { MemberId = memberId, ItemId = itemId, DateStr = dateStr });

        if (existingId.HasValue)
        {
            await ExecuteAsync("DELETE FROM workout_completions WHERE id = @Id", new { Id = existingId.Value });
            return false;
        }

        await ExecuteAsync(
            "INSERT INTO workout_completions (member_id, item_id, completed_date, created_at) VALUES (@MemberId, @ItemId, @DateStr, @Now)",
            new { MemberId = memberId, ItemId = itemId, DateStr = dateStr, Now = nowIso });
        return true;
    }

    public Task<List<WorkoutCompletionJoinedRow>> ListCompletionsInRangeAsync(int[] memberIds, string fromDate, string toDate)
        => QueryListAsync<WorkoutCompletionJoinedRow>(
            """
            SELECT wc.id, wc.member_id, wc.item_id, wc.completed_date, wc.created_at,
                   wpi.exercise_name, wpi.focus_title, wpi.sets_reps, wpi.rest_seconds
            FROM workout_completions wc
            JOIN workout_plan_items wpi ON wpi.id = wc.item_id
            WHERE wc.member_id = ANY(@Ids) AND wc.completed_date BETWEEN @From AND @To
            ORDER BY wc.completed_date DESC, wc.id DESC
            """,
            new { Ids = memberIds, From = fromDate, To = toDate });

    public Task<List<WorkoutLog>> ListCustomLogsInRangeAsync(int[] memberIds, string fromDate, string toDate)
        => QueryListAsync<WorkoutLog>(
            """
            SELECT * FROM workout_logs
            WHERE member_id = ANY(@Ids) AND log_date BETWEEN @From AND @To
            ORDER BY log_date DESC, id DESC
            """,
            new { Ids = memberIds, From = fromDate, To = toDate });

    public async Task<WorkoutLog> InsertCustomLogAsync(
        int memberId,
        string logDate,
        string exerciseName,
        string category,
        string setsReps,
        double? weightKg,
        int? durationMinutes,
        int? caloriesBurned,
        string notes,
        string createdAt)
    {
        var id = await ExecuteScalarAsync<int>(
            """
            INSERT INTO workout_logs (
              member_id, log_date, exercise_name, category, sets_reps,
              weight_kg, duration_minutes, calories_burned, notes, created_at
            ) VALUES (
              @MemberId, @LogDate, @ExerciseName, @Category, @SetsReps,
              @WeightKg, @DurationMinutes, @CaloriesBurned, @Notes, @Now
            ) RETURNING id
            """,
            new
            {
                MemberId = memberId,
                LogDate = logDate,
                ExerciseName = exerciseName,
                Category = category,
                SetsReps = setsReps,
                WeightKg = weightKg,
                DurationMinutes = durationMinutes,
                CaloriesBurned = caloriesBurned,
                Notes = notes,
                Now = createdAt
            });
        return (await GetByIdAsync(id))!;
    }

    public async Task<bool> DeleteCustomLogAsync(int memberId, int logId)
    {
        var affected = await ExecuteAsync(
            "DELETE FROM workout_logs WHERE id = @Id AND member_id = @MemberId",
            new { Id = logId, MemberId = memberId });
        return affected > 0;
    }
}
