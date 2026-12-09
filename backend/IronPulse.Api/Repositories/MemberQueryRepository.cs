using IronPulse.Api.Data;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class MemberQueryRepository : CrudRepository<MemberQuery>, IMemberQueryRepository
{
    public MemberQueryRepository(IDapperContext context) : base(context) { }

    protected override string TableName => "member_queries";

    public Task<List<MemberQuery>> ListByMemberAsync(int memberId, int limit = 30)
        => QueryListAsync<MemberQuery>(
            "SELECT * FROM member_queries WHERE member_id = @Id ORDER BY id DESC LIMIT @Limit",
            new { Id = memberId, Limit = limit });

    public async Task<MemberQuery> InsertAsync(
        int memberId, string subject, string category, string message, string createdAt)
    {
        var id = await ExecuteScalarAsync<int>(
            """
            INSERT INTO member_queries (member_id, subject, category, message, status, admin_reply, created_at)
            VALUES (@MemberId, @Subject, @Category, @Message, 'open', '', @Now)
            RETURNING id
            """,
            new { MemberId = memberId, Subject = subject, Category = category, Message = message, Now = createdAt });
        return (await GetByIdAsync(id))!;
    }

    public Task<List<AdminMemberQueryView>> ListAllWithMemberAsync(int limit = 100)
        => QueryListAsync<AdminMemberQueryView>(
            """
            SELECT q.*, m.full_name, m.member_code, m.phone
            FROM member_queries q
            JOIN members m ON m.id = q.member_id
            ORDER BY CASE WHEN q.status = 'open' THEN 0 ELSE 1 END, q.id DESC
            LIMIT @Limit
            """,
            new { Limit = limit });

    public async Task<MemberQuery> UpdateReplyAsync(int queryId, string reply, string status, string repliedAt)
    {
        await ExecuteAsync(
            "UPDATE member_queries SET admin_reply = @Reply, status = @Status, replied_at = @Now WHERE id = @Id",
            new { Reply = reply, Status = status, Now = repliedAt, Id = queryId });
        return (await GetByIdAsync(queryId))!;
    }
}
