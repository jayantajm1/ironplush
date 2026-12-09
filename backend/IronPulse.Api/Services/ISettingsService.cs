using IronPulse.Api.Models;

namespace IronPulse.Api.Services;

public interface ISettingsService
{
    Task<GymSettingsDto> GetSettingsAsync();
    Task<GymSettingsDto> UpdateSettingsAsync(Dictionary<string, string?> updates);
}
