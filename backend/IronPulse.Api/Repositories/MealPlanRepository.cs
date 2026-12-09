using IronPulse.Api.Data;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class MealPlanRepository : CrudRepository<DietLog>, IMealPlanRepository
{
    public MealPlanRepository(IDapperContext context) : base(context) { }

    protected override string TableName => "diet_logs";

    public async Task<List<MealPlanItem>> ListItemsForMemberAsync(int memberId)
    {
        var custom = await QueryListAsync<MealPlanItem>(
            "SELECT * FROM meal_plan_items WHERE member_id = @Id ORDER BY sort_order ASC, id ASC",
            new { Id = memberId });

        if (custom.Count > 0) return custom;

        return await QueryListAsync<MealPlanItem>(
            "SELECT * FROM meal_plan_items WHERE member_id IS NULL ORDER BY sort_order ASC, id ASC");
    }

    public async Task<HashSet<int>> GetCompletedItemIdsAsync(int memberId, string dateStr)
    {
        var ids = await QueryListAsync<int>(
            "SELECT item_id FROM meal_completions WHERE member_id = @Id AND completed_date = @DateStr",
            new { Id = memberId, DateStr = dateStr });
        return ids.ToHashSet();
    }

    public async Task<bool> ToggleCompletionAsync(int memberId, int itemId, string dateStr, string nowIso)
    {
        var existingId = await QueryFirstOrDefaultAsync<int?>(
            "SELECT id FROM meal_completions WHERE member_id = @MemberId AND item_id = @ItemId AND completed_date = @DateStr",
            new { MemberId = memberId, ItemId = itemId, DateStr = dateStr });

        if (existingId.HasValue)
        {
            await ExecuteAsync("DELETE FROM meal_completions WHERE id = @Id", new { Id = existingId.Value });
            return false;
        }

        await ExecuteAsync(
            "INSERT INTO meal_completions (member_id, item_id, completed_date, created_at) VALUES (@MemberId, @ItemId, @DateStr, @Now)",
            new { MemberId = memberId, ItemId = itemId, DateStr = dateStr, Now = nowIso });
        return true;
    }

    public Task<List<MealCompletionJoinedRow>> ListCompletionsInRangeAsync(int[] memberIds, string fromDate, string toDate)
        => QueryListAsync<MealCompletionJoinedRow>(
            """
            SELECT mc.id, mc.member_id, mc.item_id, mc.completed_date, mc.created_at,
                   mpi.meal_slot, mpi.title, mpi.items_description,
                   mpi.calories, mpi.protein_g, mpi.carbs_g, mpi.fats_g
            FROM meal_completions mc
            JOIN meal_plan_items mpi ON mpi.id = mc.item_id
            WHERE mc.member_id = ANY(@Ids) AND mc.completed_date BETWEEN @From AND @To
            ORDER BY mc.completed_date DESC, mpi.sort_order ASC, mc.id DESC
            """,
            new { Ids = memberIds, From = fromDate, To = toDate });

    public Task<List<DietLog>> ListCustomLogsInRangeAsync(int[] memberIds, string fromDate, string toDate)
        => QueryListAsync<DietLog>(
            """
            SELECT * FROM diet_logs
            WHERE member_id = ANY(@Ids) AND log_date BETWEEN @From AND @To
            ORDER BY log_date DESC, id DESC
            """,
            new { Ids = memberIds, From = fromDate, To = toDate });

    public async Task<DietLog> InsertCustomLogAsync(
        int memberId,
        string logDate,
        string mealSlot,
        string foodName,
        int calories,
        int proteinG,
        int carbsG,
        int fatsG,
        string notes,
        string createdAt)
    {
        var id = await ExecuteScalarAsync<int>(
            """
            INSERT INTO diet_logs (
              member_id, log_date, meal_slot, food_name, calories,
              protein_g, carbs_g, fats_g, notes, created_at
            ) VALUES (
              @MemberId, @LogDate, @MealSlot, @FoodName, @Calories,
              @ProteinG, @CarbsG, @FatsG, @Notes, @Now
            ) RETURNING id
            """,
            new
            {
                MemberId = memberId,
                LogDate = logDate,
                MealSlot = mealSlot,
                FoodName = foodName,
                Calories = calories,
                ProteinG = proteinG,
                CarbsG = carbsG,
                FatsG = fatsG,
                Notes = notes,
                Now = createdAt
            });
        return (await GetByIdAsync(id))!;
    }

    public async Task<bool> DeleteCustomLogAsync(int memberId, int logId)
    {
        var affected = await ExecuteAsync(
            "DELETE FROM diet_logs WHERE id = @Id AND member_id = @MemberId",
            new { Id = logId, MemberId = memberId });
        return affected > 0;
    }
}
