using IronPulse.Api.Data;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class AnnouncementRepository : CrudRepository<Announcement>, IAnnouncementRepository
{
    public AnnouncementRepository(IDapperContext context) : base(context) { }

    protected override string TableName => "announcements";

    public Task<List<Announcement>> ListSentAsync(int limit = 5)
        => QueryListAsync<Announcement>(
            "SELECT * FROM announcements WHERE status = 'sent' ORDER BY id DESC LIMIT @Limit",
            new { Limit = limit });

    public Task<List<Announcement>> ListScheduledAsync(int limit = 5)
        => QueryListAsync<Announcement>(
            "SELECT * FROM announcements WHERE status = 'scheduled' ORDER BY scheduled_at ASC LIMIT @Limit",
            new { Limit = limit });

    public Task<List<int>> GetDueScheduledIdsAsync(string nowLocalStr)
        => QueryListAsync<int>(
            """
            SELECT id FROM announcements
            WHERE status = 'scheduled' AND scheduled_at IS NOT NULL AND scheduled_at <= @NowStr
            ORDER BY scheduled_at ASC
            """,
            new { NowStr = nowLocalStr });

    public async Task<Announcement> CreateAsync(
        string title, string message, string audience, string channel, string status, string? scheduledAt, string createdAt)
    {
        var id = await ExecuteScalarAsync<int>(
            """
            INSERT INTO announcements (title, message, audience, channel, status, scheduled_at, created_at)
            VALUES (@Title, @Message, @Audience, @Channel, @Status, @Sched, @Now)
            RETURNING id
            """,
            new { Title = title, Message = message, Audience = audience, Channel = channel, Status = status, Sched = scheduledAt, Now = createdAt });
        return (await GetByIdAsync(id))!;
    }

    public Task UpdateStatusSendingAsync(int id)
        => ExecuteAsync("UPDATE announcements SET status = 'sending' WHERE id = @Id", new { Id = id });

    public Task UpdateDispatchResultAsync(
        int id, string status, string sentAt, int totalRecipients, int sentCount, int failedCount)
        => ExecuteAsync(
            """
            UPDATE announcements
            SET status = @Status, sent_at = @SentAt, total_recipients = @Total, sent_count = @Sent, failed_count = @Failed
            WHERE id = @Id
            """,
            new { Status = status, SentAt = sentAt, Total = totalRecipients, Sent = sentCount, Failed = failedCount, Id = id });
}
