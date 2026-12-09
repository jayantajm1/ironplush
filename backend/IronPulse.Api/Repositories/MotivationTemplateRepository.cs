using IronPulse.Api.Data;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class MotivationTemplateRepository : CrudRepository<MotivationTemplate>, IMotivationTemplateRepository
{
    public MotivationTemplateRepository(IDapperContext context) : base(context) { }

    protected override string TableName => "motivation_templates";

    public Task<List<MotivationTemplate>> ListActiveAsync()
        => QueryListAsync<MotivationTemplate>(
            "SELECT * FROM motivation_templates WHERE is_active = 1 ORDER BY id");

    public async Task<MotivationTemplate> CreateAsync(
        string title, string category, string messageTemplate, string createdAt)
    {
        var id = await ExecuteScalarAsync<int>(
            """
            INSERT INTO motivation_templates (title, category, message_template, is_active, created_at)
            VALUES (@Title, @Cat, @Body, 1, @Now)
            RETURNING id
            """,
            new { Title = title, Cat = category, Body = messageTemplate, Now = createdAt });
        return (await GetByIdAsync(id))!;
    }

    public async Task<MotivationTemplate> UpdateAsync(
        int id, string title, string category, string messageTemplate, int isActive)
    {
        await ExecuteAsync(
            """
            UPDATE motivation_templates
            SET title = @Title, category = @Cat, message_template = @Body, is_active = @Active
            WHERE id = @Id
            """,
            new { Id = id, Title = title, Cat = category, Body = messageTemplate, Active = isActive });
        return (await GetByIdAsync(id))!;
    }
}
