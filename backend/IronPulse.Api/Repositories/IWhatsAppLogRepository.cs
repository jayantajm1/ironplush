using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public interface IWhatsAppLogRepository : IBaseRepository<WhatsAppLog>
{
    Task<int?> FindIdByDedupeKeyAsync(string dedupeKey);
    Task<HashSet<string>> GetExistingDedupeKeysAsync(string[] dedupeKeys);
    Task<int> CountSentOnDateAsync(string dateStr);
    Task<List<WhatsAppLog>> ListByMemberAsync(int memberId, int limit = 20);
    Task<List<WhatsAppLog>> ListAsync(string? type, int limit);
    Task<int> InsertAsync(
        int? memberId,
        string recipientName,
        string recipientPhone,
        string messageType,
        string messageBody,
        string provider,
        string status,
        string externalMessageId,
        string errorMessage,
        string? dedupeKey,
        int? announcementId,
        string createdAt);
}
