using IronPulse.Api.Data;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class AttendanceRepository : CrudRepository<Attendance>, IAttendanceRepository
{
    public AttendanceRepository(IDapperContext context) : base(context) { }

    protected override string TableName => "attendance";

    public Task<List<string>> GetRecentDatesForMemberAsync(int memberId, int limit = 90)
        => QueryListAsync<string>(
            "SELECT attendance_date FROM attendance WHERE member_id = @MemberId ORDER BY attendance_date DESC LIMIT @Limit",
            new { MemberId = memberId, Limit = limit });

    public async Task<HashSet<int>> GetCheckedInMemberIdsForDateAsync(string dateStr)
    {
        var ids = await QueryListAsync<int>(
            "SELECT member_id FROM attendance WHERE attendance_date = @Today",
            new { Today = dateStr });
        return ids.ToHashSet();
    }

    public async Task<bool> ExistsForMemberDateAsync(int memberId, string dateStr)
        => await ExecuteScalarAsync<int>(
            "SELECT COUNT(*)::int FROM attendance WHERE member_id = @Id AND attendance_date = @Today",
            new { Id = memberId, Today = dateStr }) > 0;

    public Task<Attendance?> GetByMemberAndDateAsync(int memberId, string dateStr)
        => QueryFirstOrDefaultAsync<Attendance>(
            "SELECT * FROM attendance WHERE member_id = @MemberId AND attendance_date = @DateStr",
            new { MemberId = memberId, DateStr = dateStr });

    public Task<List<Attendance>> ListByMemberAsync(int memberId, int limit = 60)
        => QueryListAsync<Attendance>(
            "SELECT * FROM attendance WHERE member_id = @Id ORDER BY attendance_date DESC LIMIT @Limit",
            new { Id = memberId, Limit = limit });

    public Task<List<Attendance>> ListByMemberInRangeAsync(int memberId, string fromDate, string toDate)
        => QueryListAsync<Attendance>(
            """
            SELECT * FROM attendance
            WHERE member_id = @MemberId AND attendance_date BETWEEN @From AND @To
            ORDER BY attendance_date DESC
            """,
            new { MemberId = memberId, From = fromDate, To = toDate });

    public Task<List<Attendance>> ListByMembersInRangeAsync(int[] memberIds, string fromDate, string toDate)
        => QueryListAsync<Attendance>(
            """
            SELECT * FROM attendance
            WHERE member_id = ANY(@Ids) AND attendance_date BETWEEN @From AND @To
            ORDER BY attendance_date DESC, id DESC
            """,
            new { Ids = memberIds, From = fromDate, To = toDate });

    public Task<int> CountForMemberInRangeAsync(int memberId, string startDate, string endDate)
        => ExecuteScalarAsync<int>(
            "SELECT COUNT(*)::int FROM attendance WHERE member_id = @Id AND attendance_date BETWEEN @Start AND @End",
            new { Id = memberId, Start = startDate, End = endDate });

    public Task<int> CountForDateAsync(string dateStr)
        => ExecuteScalarAsync<int>(
            "SELECT COUNT(*)::int FROM attendance WHERE attendance_date = @DateStr",
            new { DateStr = dateStr });

    public Task<int> CreateAsync(int memberId, string dateStr, string checkInTime, string source, string greetingShown, string createdAt)
        => ExecuteScalarAsync<int>(
            """
            INSERT INTO attendance (member_id, attendance_date, check_in_time, source, greeting_shown, created_at)
            VALUES (@MemberId, @DateStr, @CheckIn, @Source, @Greeting, @CreatedAt)
            RETURNING id
            """,
            new
            {
                MemberId = memberId,
                DateStr = dateStr,
                CheckIn = checkInTime,
                Source = source,
                Greeting = greetingShown,
                CreatedAt = createdAt
            });

    public Task UpdateGreetingAsync(int id, string greetingShown)
        => ExecuteAsync(
            "UPDATE attendance SET greeting_shown = @Msg WHERE id = @Id",
            new { Msg = greetingShown, Id = id });

    public async Task<bool> MarkCheckOutAsync(int memberId, string dateStr, string checkOutTime)
    {
        var affected = await ExecuteAsync(
            """
            UPDATE attendance SET check_out_time = @NowTs
            WHERE member_id = @MemberId AND attendance_date = @DateStr AND check_out_time IS NULL
            """,
            new { NowTs = checkOutTime, MemberId = memberId, DateStr = dateStr });
        return affected > 0;
    }

    public Task<List<AttendanceWithMemberDto>> GetAttendanceForDateWithMembersAsync(string dateStr)
        => QueryListAsync<AttendanceWithMemberDto>(
            """
            SELECT a.id, a.member_id, a.attendance_date, a.check_in_time, a.check_out_time,
                   a.source, a.greeting_shown, m.full_name, m.member_code, m.phone,
                   m.subscription_end, p.name AS plan_name
            FROM attendance a
            JOIN members m ON m.id = a.member_id
            LEFT JOIN plans p ON p.id = m.plan_id
            WHERE a.attendance_date = @DateStr
            ORDER BY a.check_in_time DESC
            """,
            new { DateStr = dateStr });
}
