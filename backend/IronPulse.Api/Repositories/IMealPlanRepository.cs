using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class MealCompletionJoinedRow
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    public int ItemId { get; set; }
    public string CompletedDate { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
    public string MealSlot { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ItemsDescription { get; set; } = string.Empty;
    public int Calories { get; set; }
    public int ProteinG { get; set; }
    public int CarbsG { get; set; }
    public int FatsG { get; set; }
}

public interface IMealPlanRepository : IBaseRepository<DietLog>
{
    Task<List<MealPlanItem>> ListItemsForMemberAsync(int memberId);
    Task<HashSet<int>> GetCompletedItemIdsAsync(int memberId, string dateStr);
    Task<bool> ToggleCompletionAsync(int memberId, int itemId, string dateStr, string nowIso);
    Task<List<MealCompletionJoinedRow>> ListCompletionsInRangeAsync(int[] memberIds, string fromDate, string toDate);
    Task<List<DietLog>> ListCustomLogsInRangeAsync(int[] memberIds, string fromDate, string toDate);
    Task<DietLog> InsertCustomLogAsync(
        int memberId,
        string logDate,
        string mealSlot,
        string foodName,
        int calories,
        int proteinG,
        int carbsG,
        int fatsG,
        string notes,
        string createdAt);
    Task<bool> DeleteCustomLogAsync(int memberId, int logId);
}
