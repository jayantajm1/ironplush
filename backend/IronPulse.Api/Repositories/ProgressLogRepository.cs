using IronPulse.Api.Data;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class ProgressLogRepository : CrudRepository<MemberProgressLog>, IProgressLogRepository
{
    public ProgressLogRepository(IDapperContext context) : base(context) { }

    protected override string TableName => "member_progress_logs";

    public async Task<MemberProgressLog> InsertAsync(
        int memberId, string logDate, double? weightKg, double? waterLiters, string notes, string createdAt)
    {
        var id = await ExecuteScalarAsync<int>(
            """
            INSERT INTO member_progress_logs (member_id, log_date, weight_kg, water_liters, notes, created_at)
            VALUES (@MemberId, @LogDate, @Weight, @Water, @Notes, @Now)
            RETURNING id
            """,
            new
            {
                MemberId = memberId,
                LogDate = logDate,
                Weight = weightKg,
                Water = waterLiters,
                Notes = notes,
                Now = createdAt
            });
        return (await GetByIdAsync(id))!;
    }

    public Task<List<MemberProgressLog>> ListByMemberAsync(int memberId, int limit = 20)
        => QueryListAsync<MemberProgressLog>(
            "SELECT * FROM member_progress_logs WHERE member_id = @Id ORDER BY id DESC LIMIT @Limit",
            new { Id = memberId, Limit = limit });

    public Task<List<MemberProgressLog>> ListByMemberInRangeAsync(int memberId, string fromDate, string toDate)
        => QueryListAsync<MemberProgressLog>(
            """
            SELECT * FROM member_progress_logs
            WHERE member_id = @MemberId AND log_date BETWEEN @From AND @To
            ORDER BY log_date DESC, id DESC
            """,
            new { MemberId = memberId, From = fromDate, To = toDate });
}
