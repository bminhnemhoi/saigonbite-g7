using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Business.Setup;
using SaigonBite.Data;

namespace SaigonBite.Web.Infrastructure;

public static class DatabaseSetup
{
    // Applies the EF Core migrations and, on an empty database, loads the demo data.
    public static async Task PrepareDatabaseAsync(this IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SaigonBiteDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        await db.Database.MigrateAsync();
        if (!config.GetValue("Seed:DemoData", true)) return;
        await CatalogSeeder.SeedAsync(db, clock,
            adminPassword: config["Seed:AdminPassword"],
            staffPassword: config["Seed:StaffPassword"],
            customerPassword: config["Seed:CustomerPassword"]);
        await OrderHistorySeeder.SeedAsync(db, clock, config.GetValue("Seed:HistoryDays", 30));
        await scope.ServiceProvider.GetRequiredService<DemoCustomerAccounts>().PrepareAsync(db, clock.UtcNow);
        await scope.ServiceProvider.GetRequiredService<GradingDemo>().PrepareAsync(db, clock.UtcNow);
    }
}
