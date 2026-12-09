using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public interface ISettingsRepository
{
    Task<List<GymSetting>> GetAllAsync();
    Task UpsertAsync(string key, string value, string updatedAt);
}
