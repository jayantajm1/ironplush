using IronPulse.Api.Repositories;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public class DashboardService : IDashboardService
{
    private readonly ISettingsService _settings;
    private readonly IMemberService _members;
    private readonly IAutomationService _automation;
    private readonly IAttendanceService _attendance;
    private readonly IAttendanceRepository _attendanceRepo;
    private readonly IWhatsAppLogRepository _whatsAppLogRepo;
    private readonly IMemberRepository _memberRepo;
    private readonly IAnnouncementRepository _announcementRepo;

    public DashboardService(
        ISettingsService settings,
        IMemberService members,
        IAutomationService automation,
        IAttendanceService attendance,
        IAttendanceRepository attendanceRepo,
        IWhatsAppLogRepository whatsAppLogRepo,
        IMemberRepository memberRepo,
        IAnnouncementRepository announcementRepo)
    {
        _settings = settings;
        _members = members;
        _automation = automation;
        _attendance = attendance;
        _attendanceRepo = attendanceRepo;
        _whatsAppLogRepo = whatsAppLogRepo;
        _memberRepo = memberRepo;
        _announcementRepo = announcementRepo;
    }

    public async Task<object> GetDashboardAsync(string? dateStr = null)
    {
        var todayStr = string.IsNullOrWhiteSpace(dateStr) ? DateHelper.ToDateString() : dateStr;
        var cfg = await _settings.GetSettingsAsync();
        var members = await _members.ListMembersAsync(todayStr: todayStr);
        var expiring = await _automation.GetRenewalAlertCandidatesAsync(todayStr);
        var todayAttendance = await _attendance.GetAttendanceForDateAsync(todayStr);

        var activeCount = members.Count(m => m.ComputedStatus is "active" or "expiring_soon");
        var expiredCount = members.Count(m => m.ComputedStatus == "expired");

        var waToday = await _whatsAppLogRepo.CountSentOnDateAsync(todayStr);
        var monthlyRevenue = await _memberRepo.GetMonthlyRevenueAsync(todayStr[..7]);

        var trend = new List<object>();
        for (int i = 6; i >= 0; i--)
        {
            var d = DateHelper.AddDays(todayStr, -i);
            var cnt = await _attendanceRepo.CountForDateAsync(d);
            trend.Add(new { date = d, count = cnt });
        }

        var upcomingAnnouncements = await _announcementRepo.ListScheduledAsync(5);
        var spotlight = await _attendance.PickDailyMotivationAsync(0, "Champions", "Peak Fitness", 1, todayStr);

        return new
        {
            date = todayStr,
            settings = new
            {
                gym_name = cfg.GymName,
                currency_symbol = cfg.CurrencySymbol,
                renewal_alert_days_before = cfg.RenewalAlertDaysBefore,
                whatsapp_provider = cfg.WhatsappProvider
            },
            kpis = new
            {
                totalMembers = members.Count,
                activeMembers = activeCount,
                expiringSoonCount = expiring.Count,
                expiredCount,
                todayCheckins = todayAttendance.Count,
                attendanceRate = activeCount > 0 ? (int)Math.Round((double)todayAttendance.Count / activeCount * 100) : 0,
                whatsappSentToday = waToday,
                monthlyRevenue
            },
            expiringSoonMembers = expiring,
            todayAttendance,
            upcomingAnnouncements,
            dailyMotivationSpotlight = new { title = spotlight.Title, category = spotlight.Category, message = spotlight.Message },
            attendanceTrend = trend
        };
    }
}
