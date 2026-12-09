using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public interface IProgressLogRepository : IBaseRepository<MemberProgressLog>
{
    Task<MemberProgressLog> InsertAsync(int memberId, string logDate, double? weightKg, double? waterLiters, string notes, string createdAt);
    Task<List<MemberProgressLog>> ListByMemberAsync(int memberId, int limit = 20);
    Task<List<MemberProgressLog>> ListByMemberInRangeAsync(int memberId, string fromDate, string toDate);
}
