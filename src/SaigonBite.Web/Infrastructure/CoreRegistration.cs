using SaigonBite.Business.Accounts;
using SaigonBite.Business.Catalog;
using SaigonBite.Business.Hubs;
using SaigonBite.Business.Reports;

namespace SaigonBite.Web.Infrastructure;

public static class CoreRegistration
{
    // Shared services and UC2 (owner 524H0169).
    public static IServiceCollection AddSaigonBiteCore(this IServiceCollection services)
    {
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IHubLoadService, HubLoadService>();
        services.AddScoped<IHubService, HubService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<IHubUtilizationReportService, HubUtilizationReportService>();
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
