using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public interface IMotivationTemplateRepository : IBaseRepository<MotivationTemplate>
{
    Task<List<MotivationTemplate>> ListActiveAsync();
    Task<MotivationTemplate> CreateAsync(string title, string category, string messageTemplate, string createdAt);
    Task<MotivationTemplate> UpdateAsync(int id, string title, string category, string messageTemplate, int isActive);
}
