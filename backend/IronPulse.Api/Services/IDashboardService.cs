namespace IronPulse.Api.Services;

public interface IDashboardService
{
    Task<object> GetDashboardAsync(string? dateStr = null);
}
