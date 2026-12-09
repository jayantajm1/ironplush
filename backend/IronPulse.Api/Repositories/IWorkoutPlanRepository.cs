using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class WorkoutCompletionJoinedRow
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    public int ItemId { get; set; }
    public string CompletedDate { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
    public string ExerciseName { get; set; } = string.Empty;
    public string FocusTitle { get; set; } = string.Empty;
    public string SetsReps { get; set; } = string.Empty;
    public int RestSeconds { get; set; }
}

public interface IWorkoutPlanRepository : IBaseRepository<WorkoutLog>
{
    Task<List<WorkoutPlanItem>> ListItemsForMemberAsync(int memberId);
    Task<HashSet<int>> GetCompletedItemIdsAsync(int memberId, string dateStr);
    Task<bool> ToggleCompletionAsync(int memberId, int itemId, string dateStr, string nowIso);
    Task<List<WorkoutCompletionJoinedRow>> ListCompletionsInRangeAsync(int[] memberIds, string fromDate, string toDate);
    Task<List<WorkoutLog>> ListCustomLogsInRangeAsync(int[] memberIds, string fromDate, string toDate);
    Task<WorkoutLog> InsertCustomLogAsync(
        int memberId,
        string logDate,
        string exerciseName,
        string category,
        string setsReps,
        double? weightKg,
        int? durationMinutes,
        int? caloriesBurned,
        string notes,
        string createdAt);
    Task<bool> DeleteCustomLogAsync(int memberId, int logId);
}
