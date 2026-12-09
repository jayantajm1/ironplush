using IronPulse.Api.Data;
using IronPulse.Api.Repositories;
using IronPulse.Api.Services;

namespace IronPulse.Api.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Data Access Layer (Dapper context and IRepository -> Repository bindings).
    /// </summary>
    public static IServiceCollection AddDataAccessLayer(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton<IDapperContext>(_ => new DapperContext(connectionString));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPlanRepository, PlanRepository>();
        services.AddScoped<ISettingsRepository, SettingsRepository>();
        services.AddScoped<IMemberRepository, MemberRepository>();
        services.AddScoped<IAttendanceRepository, AttendanceRepository>();
        services.AddScoped<IMotivationTemplateRepository, MotivationTemplateRepository>();
        services.AddScoped<IAnnouncementRepository, AnnouncementRepository>();
        services.AddScoped<IWhatsAppLogRepository, WhatsAppLogRepository>();
        services.AddScoped<IWorkoutPlanRepository, WorkoutPlanRepository>();
        services.AddScoped<IMealPlanRepository, MealPlanRepository>();
        services.AddScoped<IProgressLogRepository, ProgressLogRepository>();
        services.AddScoped<ICommunityRepository, CommunityRepository>();
        services.AddScoped<IMemberQueryRepository, MemberQueryRepository>();

        return services;
    }

    /// <summary>
    /// Registers the Business Access Layer (IService -> Service bindings).
    /// </summary>
    public static IServiceCollection AddBusinessLogicLayer(this IServiceCollection services)
    {
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<IWhatsAppService, WhatsAppService>();
        services.AddScoped<IPlanService, PlanService>();
        services.AddScoped<IMemberService, MemberService>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<IAutomationService, AutomationService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IMemberPortalService, MemberPortalService>();
        services.AddScoped<IHistoryService, HistoryService>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }
}
