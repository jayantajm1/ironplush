using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public class AutomationBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AutomationBackgroundService> _logger;

    public AutomationBackgroundService(IServiceScopeFactory scopeFactory, ILogger<AutomationBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                using var scope = _scopeFactory.CreateScope();
                var settings = scope.ServiceProvider.GetRequiredService<ISettingsService>();
                var automation = scope.ServiceProvider.GetRequiredService<IAutomationService>();

                var cfg = await settings.GetSettingsAsync();
                var todayStr = DateHelper.ToDateString();
                var hhmm = DateHelper.NowTimeHHMM();
                var nowStr = DateHelper.NowIsoLocal();

                if (cfg.DailyGreetingEnabled && string.CompareOrdinal(hhmm, cfg.DailyGreetingTime) >= 0)
                    await automation.RunDailyGreetingJobAsync(todayStr);

                if (cfg.RenewalAlertEnabled && string.CompareOrdinal(hhmm, cfg.RenewalAlertTime) >= 0)
                    await automation.RunRenewalAlertsJobAsync(todayStr);

                if (cfg.AnnouncementSchedulerEnabled)
                    await automation.RunDueScheduledAnnouncementsAsync(nowStr);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during automation scheduler tick");
            }
        }
    }
}
