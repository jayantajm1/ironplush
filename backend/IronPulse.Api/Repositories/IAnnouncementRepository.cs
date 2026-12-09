using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public interface IAnnouncementRepository : IBaseRepository<Announcement>
{
    Task<List<Announcement>> ListSentAsync(int limit = 5);
    Task<List<Announcement>> ListScheduledAsync(int limit = 5);
    Task<List<int>> GetDueScheduledIdsAsync(string nowLocalStr);
    Task<Announcement> CreateAsync(string title, string message, string audience, string channel, string status, string? scheduledAt, string createdAt);
    Task UpdateStatusSendingAsync(int id);
    Task UpdateDispatchResultAsync(int id, string status, string sentAt, int totalRecipients, int sentCount, int failedCount);
}
