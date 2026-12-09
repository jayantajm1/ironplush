using IronPulse.Api.Models;
using IronPulse.Api.Repositories;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Services;

public class PlanService : IPlanService
{
    private readonly IPlanRepository _planRepo;

    public PlanService(IPlanRepository planRepo)
    {
        _planRepo = planRepo;
    }

    public Task<List<Plan>> ListPlansAsync(bool activeOnly = false)
        => _planRepo.ListOrderedAsync(activeOnly);

    public Task<Plan> CreatePlanAsync(string name, int durationDays, double price, string? description)
    {
        if (string.IsNullOrWhiteSpace(name) || durationDays <= 0 || price < 0)
            throw new HttpStatusException(400, "Invalid plan data");

        return _planRepo.CreateAsync(
            name.Trim(), durationDays, price, description?.Trim() ?? "", DateHelper.NowIsoLocal());
    }

    public async Task<Plan?> UpdatePlanAsync(
        int id, string? name, int? durationDays, double? price, string? description, bool? isActive)
    {
        var existing = await _planRepo.GetByIdAsync(id);
        if (existing is null) return null;

        return await _planRepo.UpdateAsync(
            id,
            !string.IsNullOrWhiteSpace(name) ? name.Trim() : existing.Name,
            durationDays is > 0 ? durationDays.Value : existing.DurationDays,
            price is >= 0 ? price.Value : existing.Price,
            description ?? existing.Description,
            isActive.HasValue ? (isActive.Value ? 1 : 0) : existing.IsActive);
    }
}
