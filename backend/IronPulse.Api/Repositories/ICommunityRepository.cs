using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class CommunityMessageWithLikesRow : CommunityMessage
{
    public int LikesCount { get; set; }
}

public interface ICommunityRepository : IBaseRepository<CommunityMessage>
{
    Task<List<CommunityMessageWithLikesRow>> ListMessagesWithLikesAsync(int limit = 50);
    Task<HashSet<int>> GetLikedMessageIdsAsync(int memberId);
    Task<CommunityMessage> InsertMessageAsync(
        int? memberId, string authorName, string authorRole, string authorBadge, string category, string message, string createdAt);
    Task<bool> ToggleLikeAsync(int messageId, int memberId);
}
