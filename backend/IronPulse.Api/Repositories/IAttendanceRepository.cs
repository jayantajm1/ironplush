using System.Text.Json.Serialization;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class AttendanceWithMemberDto
{
    public int Id { get; set; }
    [JsonPropertyName("member_id")] public int MemberId { get; set; }
    [JsonPropertyName("attendance_date")] public string AttendanceDate { get; set; } = string.Empty;
    [JsonPropertyName("check_in_time")] public string CheckInTime { get; set; } = string.Empty;
    [JsonPropertyName("check_out_time")] public string? CheckOutTime { get; set; }
    public string Source { get; set; } = string.Empty;
    [JsonPropertyName("greeting_shown")] public string GreetingShown { get; set; } = string.Empty;
    [JsonPropertyName("full_name")] public string FullName { get; set; } = string.Empty;
    [JsonPropertyName("member_code")] public string MemberCode { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    [JsonPropertyName("subscription_end")] public string SubscriptionEnd { get; set; } = string.Empty;
    [JsonPropertyName("plan_name")] public string? PlanName { get; set; }
}

public interface IAttendanceRepository : IBaseRepository<Attendance>
{
    Task<List<string>> GetRecentDatesForMemberAsync(int memberId, int limit = 90);
    Task<HashSet<int>> GetCheckedInMemberIdsForDateAsync(string dateStr);
    Task<bool> ExistsForMemberDateAsync(int memberId, string dateStr);
    Task<Attendance?> GetByMemberAndDateAsync(int memberId, string dateStr);
    Task<List<Attendance>> ListByMemberAsync(int memberId, int limit = 60);
    Task<List<Attendance>> ListByMemberInRangeAsync(int memberId, string fromDate, string toDate);
    Task<List<Attendance>> ListByMembersInRangeAsync(int[] memberIds, string fromDate, string toDate);
    Task<int> CountForMemberInRangeAsync(int memberId, string startDate, string endDate);
    Task<int> CountForDateAsync(string dateStr);
    Task<int> CreateAsync(int memberId, string dateStr, string checkInTime, string source, string greetingShown, string createdAt);
    Task UpdateGreetingAsync(int id, string greetingShown);
    Task<bool> MarkCheckOutAsync(int memberId, string dateStr, string checkOutTime);
    Task<List<AttendanceWithMemberDto>> GetAttendanceForDateWithMembersAsync(string dateStr);
}
