using IronPulse.Api.Models;
using IronPulse.Api.Repositories;

namespace IronPulse.Api.Services;

public interface IAttendanceService
{
    Task<GreetingPayload> PickDailyMotivationAsync(int memberId, string fullName, string goal, int streak, string? dateStr = null);
    Task<object> MarkAttendanceAsync(int memberId, string source = "mobile", string? dateStr = null);
    Task<object> KioskCheckInByCodeAsync(string memberCode);
    Task<bool> MarkCheckOutAsync(int memberId, string? dateStr = null);
    Task<List<AttendanceWithMemberDto>> GetAttendanceForDateAsync(string? dateStr = null);
}
