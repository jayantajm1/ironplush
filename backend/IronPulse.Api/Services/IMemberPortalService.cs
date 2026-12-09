using IronPulse.Api.Models;
using IronPulse.Api.Repositories;

namespace IronPulse.Api.Services;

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

public interface IMemberPortalService
{
    Task<Member?> AuthenticateMemberAsync(string identifier, string pin);
    Task UpdateMemberPinAsync(int memberId, string currentPin, string newPin);
    Task<object> GetOverviewAsync(int memberId, string? todayStr = null);
    Task<object> GetAttendanceStatsAsync(int memberId, string? todayStr = null);
    Task<DailyPlansResult> GetDailyPlansAsync(int memberId, string? todayStr = null);
    Task<bool> ToggleWorkoutItemAsync(int memberId, int itemId, string? todayStr = null);
    Task<bool> ToggleMealItemAsync(int memberId, int itemId, string? todayStr = null);
    Task<object> GetWeeklyGoalDtoAsync(int memberId, string? todayStr = null);
    Task UpdateWeeklyGoalAsync(
        int memberId, int? weeklyWorkoutTarget, string? weeklyGoalNote, double? currentWeightKg, double? targetWeightKg);
    Task<MemberProgressLog> LogProgressAsync(
        int memberId, double? weightKg, double? waterLiters, string? notes, string? todayStr = null);
    Task<List<MemberProgressLog>> ListProgressAsync(int memberId);
    Task<List<object>> ListCommunityMessagesAsync(int? viewerMemberId = null);
    Task<CommunityMessage> PostCommunityMessageAsync(
        int? memberId, string authorName, string authorRole, string authorBadge, string category, string message);
    Task<bool> DeleteCommunityMessageAsync(int id);
    Task<bool> ToggleCommunityLikeAsync(int messageId, int memberId);
    Task<List<MemberQuery>> ListMemberQueriesAsync(int memberId);
    Task<MemberQuery> CreateMemberQueryAsync(int memberId, string subject, string category, string message);
    Task<List<AdminMemberQueryView>> ListAllQueriesAdminAsync();
    Task<(MemberQuery Query, Member Member)> ReplyMemberQueryAsync(int queryId, string reply, string status = "replied");
}
