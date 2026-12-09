using IronPulse.Api.Models;

namespace IronPulse.Api.Services;

public interface IHistoryService
{
    Task<WorkoutLog> LogWorkoutAsync(
        int memberId,
        string? logDate,
        string exerciseName,
        string? category,
        string? setsReps,
        double? weightKg,
        int? durationMinutes,
        int? caloriesBurned,
        string? notes);

    Task<bool> DeleteWorkoutLogAsync(int memberId, int logId);

    Task<DietLog> LogDietAsync(
        int memberId,
        string? logDate,
        string? mealSlot,
        string foodName,
        int calories,
        int proteinG,
        int carbsG,
        int fatsG,
        string? notes);

    Task<bool> DeleteDietLogAsync(int memberId, int logId);

    Task<object> GetMemberWorkoutHistoryAsync(
        int memberId, string? fromDate = null, string? toDate = null, int days = 30);

    Task<object> GetMemberDietHistoryAsync(
        int memberId, string? fromDate = null, string? toDate = null, int days = 30);

    Task<object> GetAllUsersHistoryAdminAsync(
        int? memberId = null,
        string? type = "all",
        string? fromDate = null,
        string? toDate = null,
        int days = 30,
        string? search = null);

    Task<object> GetSingleMemberFullHistoryAdminAsync(
        int memberId, string? fromDate = null, string? toDate = null, int days = 30);
}
