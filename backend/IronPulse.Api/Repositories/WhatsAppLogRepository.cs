using IronPulse.Api.Data;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class WhatsAppLogRepository : CrudRepository<WhatsAppLog>, IWhatsAppLogRepository
{
    public WhatsAppLogRepository(IDapperContext context) : base(context) { }

    protected override string TableName => "whatsapp_logs";

    public Task<int?> FindIdByDedupeKeyAsync(string dedupeKey)
        => QueryFirstOrDefaultAsync<int?>(
            "SELECT id FROM whatsapp_logs WHERE dedupe_key = @DedupeKey",
            new { DedupeKey = dedupeKey });

    public async Task<HashSet<string>> GetExistingDedupeKeysAsync(string[] dedupeKeys)
    {
        if (dedupeKeys.Length == 0) return new HashSet<string>();
        var list = await QueryListAsync<string>(
            "SELECT dedupe_key FROM whatsapp_logs WHERE dedupe_key = ANY(@Keys)",
            new { Keys = dedupeKeys });
        return list.ToHashSet();
    }

    public Task<int> CountSentOnDateAsync(string dateStr)
        => ExecuteScalarAsync<int>(
            "SELECT COUNT(*)::int FROM whatsapp_logs WHERE substr(created_at, 1, 10) = @Today",
            new { Today = dateStr });

    public Task<List<WhatsAppLog>> ListByMemberAsync(int memberId, int limit = 20)
        => QueryListAsync<WhatsAppLog>(
            "SELECT * FROM whatsapp_logs WHERE member_id = @Id ORDER BY id DESC LIMIT @Limit",
            new { Id = memberId, Limit = limit });

    public Task<List<WhatsAppLog>> ListAsync(string? type, int limit)
    {
        if (!string.IsNullOrWhiteSpace(type) && type != "all")
        {
            return QueryListAsync<WhatsAppLog>(
                "SELECT * FROM whatsapp_logs WHERE message_type = @Type ORDER BY id DESC LIMIT @Limit",
                new { Type = type, Limit = limit });
        }
        return QueryListAsync<WhatsAppLog>(
            "SELECT * FROM whatsapp_logs ORDER BY id DESC LIMIT @Limit",
            new { Limit = limit });
    }

    public Task<int> InsertAsync(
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
        string createdAt)
        => ExecuteScalarAsync<int>(
            """
            INSERT INTO whatsapp_logs (
              member_id, recipient_name, recipient_phone, message_type,
              message_body, provider, status, external_message_id, error_message,
              dedupe_key, announcement_id, created_at
            ) VALUES (
              @MemberId, @RecipientName, @RecipientPhone, @MessageType,
              @MessageBody, @Provider, @Status, @ExternalId, @ErrorMsg,
              @DedupeKey, @AnnouncementId, @CreatedAt
            ) RETURNING id
            """,
            new
            {
                MemberId = memberId,
                RecipientName = recipientName,
                RecipientPhone = recipientPhone,
                MessageType = messageType,
                MessageBody = messageBody,
                Provider = provider,
                Status = status,
                ExternalId = externalMessageId,
                ErrorMsg = errorMessage,
                DedupeKey = dedupeKey,
                AnnouncementId = announcementId,
                CreatedAt = createdAt
            });
}
