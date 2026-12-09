using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public interface IPlanRepository : IBaseRepository<Plan>
{
    Task<List<Plan>> ListOrderedAsync(bool activeOnly = false);
    Task<int?> GetFirstActivePlanIdAsync();
    Task<Plan> CreateAsync(string name, int durationDays, double price, string description, string createdAt);
    Task<Plan> UpdateAsync(int id, string name, int durationDays, double price, string description, int isActive);
}
