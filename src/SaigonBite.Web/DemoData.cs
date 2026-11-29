using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Business;
using SaigonBite.Data;

namespace SaigonBite.Web;

internal static class DemoData
{
    public static async Task SeedAsync(SaigonBiteDbContext db, UserManager<AppUser> users, string password)
    {
        if (!await db.Hubs.AnyAsync())
        {
            db.Hubs.AddRange(
                new KitchenHub { Id = 1, Name = "Hub TD · Thảo Điền", Capacity = 20, Latitude = 10.8053m, Longitude = 106.7401m },
                new KitchenHub { Id = 2, Name = "Hub D1 · Bến Thành", Capacity = 15, Latitude = 10.7725m, Longitude = 106.6980m });
            db.Catalog.AddRange(
                Item(1, "Phở bò tái", "Bếp Việt", 75_000, "pho-bo-tai.jpg"),
                Item(1, "Cơm tấm sườn", "Bếp Việt", 85_000, "com-tam-suon.jpg"),
                Item(1, "Poke cá hồi", "Healthy Bowls", 145_000, "poke-ca-hoi.jpg"),
                Item(2, "Bánh mì đặc biệt", "Bếp Việt", 55_000, "banh-mi-dac-biet.jpg"),
                Item(2, "Bún bò Huế", "Bếp Việt", 85_000, "bun-bo-hue.jpg"),
                Item(2, "Salad gà nướng", "Healthy Bowls", 125_000, "salad-ga-nuong.jpg"));
            db.Vouchers.Add(new Voucher("SAIGON10", VoucherType.Percent, 10, 50_000, 100_000,
                new DateOnly(2026, 1, 1), new DateOnly(2099, 12, 31), true));
            db.OrderSettings.Add(new OrderSettings());
            await db.SaveChangesAsync();
        }
        await AddAsync(users, "local", OrderRole.Customer, password);
        await AddAsync(users, "tourist", OrderRole.Customer, password, CustomerType.Tourist);
        await AddAsync(users, "kitchen", OrderRole.Kitchen, password, hubId: 1);
        await AddAsync(users, "shipper", OrderRole.Shipper, password);
        await AddAsync(users, "admin", OrderRole.Admin, password);
    }

    private static CatalogItem Item(int hub, string name, string category, decimal price, string image)
        => new() { HubId = hub, Name = name, BrandCategory = category, Price = price, ImageFile = image };

    private static async Task AddAsync(UserManager<AppUser> users, string name, OrderRole role, string password,
        CustomerType customerType = CustomerType.Local, int? hubId = null)
    {
        if (await users.FindByNameAsync(name) is not null)
            return;
        IdentityResult result = await users.CreateAsync(new AppUser
        {
            UserName = name,
            OrderRole = role,
            CustomerType = customerType,
            HubId = hubId
        }, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
    }
}
