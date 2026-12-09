using System.Text.Json.Serialization;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class AdminMemberQueryView : MemberQuery
{
    [JsonPropertyName("full_name")] public string FullName { get; set; } = string.Empty;
    [JsonPropertyName("member_code")] public string MemberCode { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}

public interface IMemberQueryRepository : IBaseRepository<MemberQuery>
{
    Task<List<MemberQuery>> ListByMemberAsync(int memberId, int limit = 30);
    Task<MemberQuery> InsertAsync(int memberId, string subject, string category, string message, string createdAt);
    Task<List<AdminMemberQueryView>> ListAllWithMemberAsync(int limit = 100);
    Task<MemberQuery> UpdateReplyAsync(int queryId, string reply, string status, string repliedAt);
}
