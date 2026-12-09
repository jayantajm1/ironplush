using IronPulse.Api.Data;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class CommunityRepository : CrudRepository<CommunityMessage>, ICommunityRepository
{
    public CommunityRepository(IDapperContext context) : base(context) { }

    protected override string TableName => "community_messages";

    public Task<List<CommunityMessageWithLikesRow>> ListMessagesWithLikesAsync(int limit = 50)
        => QueryListAsync<CommunityMessageWithLikesRow>(
            """
            SELECT cm.*,
                   COALESCE((SELECT COUNT(*)::int FROM community_likes cl WHERE cl.message_id = cm.id), 0) AS likes_count
            FROM community_messages cm
            ORDER BY cm.id DESC
            LIMIT @Limit
            """,
            new { Limit = limit });

    public async Task<HashSet<int>> GetLikedMessageIdsAsync(int memberId)
    {
        var ids = await QueryListAsync<int>(
            "SELECT message_id FROM community_likes WHERE member_id = @Id",
            new { Id = memberId });
        return ids.ToHashSet();
    }

    public async Task<CommunityMessage> InsertMessageAsync(
        int? memberId, string authorName, string authorRole, string authorBadge, string category, string message, string createdAt)
    {
        var id = await ExecuteScalarAsync<int>(
            """
            INSERT INTO community_messages (member_id, author_name, author_role, author_badge, category, message, created_at)
            VALUES (@MemberId, @AuthorName, @AuthorRole, @AuthorBadge, @Category, @Message, @Now)
            RETURNING id
            """,
            new
            {
                MemberId = memberId,
                AuthorName = authorName,
                AuthorRole = authorRole,
                AuthorBadge = authorBadge,
                Category = category,
                Message = message,
                Now = createdAt
            });
        return (await GetByIdAsync(id))!;
    }

    public async Task<bool> ToggleLikeAsync(int messageId, int memberId)
    {
        var exists = await ExecuteScalarAsync<int>(
            "SELECT COUNT(*)::int FROM community_likes WHERE message_id = @MsgId AND member_id = @MemberId",
            new { MsgId = messageId, MemberId = memberId }) > 0;

        if (exists)
        {
            await ExecuteAsync(
                "DELETE FROM community_likes WHERE message_id = @MsgId AND member_id = @MemberId",
                new { MsgId = messageId, MemberId = memberId });
            return false;
        }

        await ExecuteAsync(
            "INSERT INTO community_likes (message_id, member_id) VALUES (@MsgId, @MemberId)",
            new { MsgId = messageId, MemberId = memberId });
        return true;
    }
}
