using IronPulse.Api.Models;

namespace IronPulse.Api.Services;

public interface IAutomationService
{
    Task<List<RenewalCandidateDto>> GetRenewalAlertCandidatesAsync(string? todayStr = null);
    Task<JobRunSummary> RunDailyGreetingJobAsync(string? todayStr = null, bool skipDedupe = false);
    Task<JobRunSummary> RunRenewalAlertsJobAsync(string? todayStr = null, bool skipDedupe = false);
    Task<Announcement> DispatchAnnouncementAsync(int announcementId, string? todayStr = null);
    Task<int> RunDueScheduledAnnouncementsAsync(string? nowLocalStr = null);

    Task<List<MotivationTemplate>> ListMotivationTemplatesAsync();
    Task<MotivationTemplate> CreateMotivationTemplateAsync(string title, string category, string messageTemplate);
    Task<MotivationTemplate?> UpdateMotivationTemplateAsync(int id, string? title, string? category, string? messageTemplate, bool? isActive);
    Task<bool> DeleteMotivationTemplateAsync(int id);

    Task<List<Announcement>> ListAnnouncementsAsync();
    Task<Announcement> CreateAnnouncementAsync(string title, string message, string? audience, string? channel, string? mode, string? scheduledAt);
    Task<bool> DeleteAnnouncementAsync(int id);

    Task<List<WhatsAppLog>> ListWhatsAppLogsAsync(string? type = "all", int limit = 100);
}
