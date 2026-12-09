using IronPulse.Api.Models;

namespace IronPulse.Api.Services;

public interface IPlanService
{
    Task<List<Plan>> ListPlansAsync(bool activeOnly = false);
    Task<Plan> CreatePlanAsync(string name, int durationDays, double price, string? description);
    Task<Plan?> UpdatePlanAsync(int id, string? name, int? durationDays, double? price, string? description, bool? isActive);
}
