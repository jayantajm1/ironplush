using IronPulse.Api.Data;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class PlanRepository : CrudRepository<Plan>, IPlanRepository
{
    public PlanRepository(IDapperContext context) : base(context) { }

    protected override string TableName => "plans";
    protected override string DefaultOrderBy => "duration_days ASC";

    public Task<List<Plan>> ListOrderedAsync(bool activeOnly = false)
    {
        var sql = activeOnly
            ? "SELECT * FROM plans WHERE is_active = 1 ORDER BY duration_days ASC"
            : "SELECT * FROM plans ORDER BY duration_days ASC";
        return QueryListAsync<Plan>(sql);
    }

    public Task<int?> GetFirstActivePlanIdAsync()
        => QueryFirstOrDefaultAsync<int?>(
            "SELECT id FROM plans WHERE is_active = 1 ORDER BY duration_days ASC LIMIT 1");

    public async Task<Plan> CreateAsync(
        string name, int durationDays, double price, string description, string createdAt)
    {
        var id = await ExecuteScalarAsync<int>(
            """
            INSERT INTO plans (name, duration_days, price, description, is_active, created_at)
            VALUES (@Name, @Days, @Price, @Desc, 1, @Now)
            RETURNING id
            """,
            new { Name = name, Days = durationDays, Price = price, Desc = description, Now = createdAt });
        return (await GetByIdAsync(id))!;
    }

    public async Task<Plan> UpdateAsync(
        int id, string name, int durationDays, double price, string description, int isActive)
    {
        await ExecuteAsync(
            """
            UPDATE plans
            SET name = @Name, duration_days = @Days, price = @Price, description = @Desc, is_active = @Active
            WHERE id = @Id
            """,
            new { Id = id, Name = name, Days = durationDays, Price = price, Desc = description, Active = isActive });
        return (await GetByIdAsync(id))!;
    }
}
