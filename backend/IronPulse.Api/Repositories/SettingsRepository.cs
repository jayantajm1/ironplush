using IronPulse.Api.Data;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class SettingsRepository : BaseRepository, ISettingsRepository
{
    public SettingsRepository(IDapperContext context) : base(context) { }

    public Task<List<GymSetting>> GetAllAsync()
        => QueryListAsync<GymSetting>("SELECT key, value, updated_at FROM settings");

    public Task UpsertAsync(string key, string value, string updatedAt)
        => ExecuteAsync(
            """
            INSERT INTO settings (key, value, updated_at)
            VALUES (@Key, @Value, @Now)
            ON CONFLICT (key) DO UPDATE SET value = EXCLUDED.value, updated_at = EXCLUDED.updated_at
            """,
            new { Key = key, Value = value, Now = updatedAt });
}
