using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Setup;

// Demo data for an empty database: hubs, brands, menu, delivery areas, accounts and vouchers.
// The menu prices reproduce the two worked examples (205,000 and 269,000 VND).
public static class CatalogSeeder
{
    public const string AdminPassword = "Admin@2026";
    public const string StaffPassword = "Staff@2026";
    public const string CustomerPassword = "Customer@2026";

    public static async Task SeedAsync(SaigonBiteDbContext db, IClock clock, CancellationToken ct = default,
        string? adminPassword = null, string? staffPassword = null, string? customerPassword = null)
    {
        if (await db.Hubs.AnyAsync(ct)) return;
        var now = clock.UtcNow;
        var hasher = new PasswordHasher<User>();
        adminPassword ??= AdminPassword;
        staffPassword ??= StaffPassword;
        customerPassword ??= CustomerPassword;

        // ---- brands and menu ----
        var pho = new Brand { Code = "PE", Name = "Pho Express", Category = "Noodles & soups", Tagline = "Phở, bún bò Huế, bún chả" };
        var banhMi = new Brand { Code = "BC", Name = "Banh Mi Corner", Category = "Street food", Tagline = "Bánh mì, gỏi cuốn, cơm tấm, cà phê" };
        var bowl = new Brand { Code = "GB", Name = "Green Bowl", Category = "Healthy bowls", Tagline = "Poke cá hồi, salad gà nướng, nước ép" };
        pho.Items.AddRange(new[]
        {
            Item("Phở bò tái", "Rare beef phở", "Nước dùng hầm 12 tiếng, bò tái, quẩy giòn", 65_000, "pho-bo-tai.jpg"),
            Item("Phở gà", "Chicken phở", "Gà ta xé, hành lá, chanh", 60_000, "pho-ga.jpg"),
            Item("Bún bò Huế", "Hue spicy beef noodles", "Bò bắp, giò heo, sả ớt", 70_000, "bun-bo-hue.jpg"),
            Item("Bún chả Hà Nội", "Hanoi grilled pork noodles", "Chả nướng than, nước mắm chua ngọt", 65_000, "bun-cha.jpg", available: false),
        });
        banhMi.Items.AddRange(new[]
        {
            Item("Bánh mì thịt nướng", "Grilled pork bánh mì", "Thịt nướng sả, đồ chua, rau thơm", 35_000, "banh-mi-thit-nuong.jpg"),
            Item("Bánh mì đặc biệt", "Special bánh mì", "Pate, chả lụa, thịt nguội, bơ trứng", 40_000, "banh-mi-dac-biet.jpg"),
            Item("Gỏi cuốn tôm thịt", "Fresh spring rolls", "Tôm, thịt luộc, bún, chấm tương đậu", 35_000, "goi-cuon.jpg"),
            Item("Cơm tấm sườn", "Broken rice with pork chop", "Sườn nướng, bì, chả trứng", 55_000, "com-tam-suon.jpg"),
            Item("Cà phê sữa đá", "Iced milk coffee", "Phin truyền thống, sữa đặc", 25_000, "ca-phe-sua-da.jpg"),
        });
        bowl.Items.AddRange(new[]
        {
            Item("Poke cá hồi", "Salmon poke bowl", "Cá hồi Na Uy, cơm gạo lứt, bơ, rong biển", 100_000, "poke-ca-hoi.jpg"),
            Item("Salad gà nướng", "Grilled chicken salad", "Ức gà nướng, rau mầm, sốt mè rang", 85_000, "salad-ga-nuong.jpg"),
            Item("Bowl đậu hũ", "Tofu rice bowl", "Đậu hũ non, nấm, rau củ hấp", 75_000, "bowl-dau-hu.jpg"),
            Item("Nước cam tươi", "Fresh orange juice", "Cam vắt, không thêm đường", 35_000, "nuoc-cam.jpg"),
        });
        db.Brands.AddRange(pho, banhMi, bowl);

        // ---- hubs (capacity = concurrent orders) ----
        var d1 = Hub("D1", "Hub D1 · Quận 1", "Quận 1", "72 Lê Thánh Tôn, Bến Nghé", 25, pho, banhMi, bowl);
        var bt = Hub("BT", "Hub BT · Bình Thạnh", "Bình Thạnh", "208 Điện Biên Phủ, P.17", 19, pho, banhMi);
        var td = Hub("TD", "Hub TD · Thủ Đức", "Thủ Đức", "15 Võ Văn Ngân, Linh Chiểu", 20, pho, banhMi, bowl);
        var q7 = Hub("Q7", "Hub Q7 · Phú Mỹ Hưng", "Quận 7", "23 Nguyễn Lương Bằng, Tân Phú", 18, bowl, pho);
        var gv = Hub("GV", "Hub GV · Gò Vấp", "Gò Vấp", "301 Quang Trung, P.10", 15, banhMi);
        gv.IsActive = false;
        gv.DeactivatedAtUtc = new DateTime(2026, 11, 2, 3, 0, 0, DateTimeKind.Utc);
        db.Hubs.AddRange(d1, bt, td, q7, gv);

        // ---- delivery areas with the stored hub-to-address road distance (km) ----
        Area(db, "Landmark 81 · Bình Thạnh", "720A Điện Biên Phủ, P.22, Bình Thạnh", (td, 3.2m), (bt, 1.6m), (d1, 3.9m), (q7, 9.5m), (gv, 6.8m));
        Area(db, "Saigon Riverside Hotel · Thảo Điền", "8 Quốc Hương, Thảo Điền, TP Thủ Đức", (td, 2.4m), (bt, 3.6m), (d1, 5.2m), (q7, 10.4m), (gv, 8.6m));
        Area(db, "Chợ Bến Thành · Quận 1", "Lê Lợi, Bến Thành, Quận 1", (d1, 0.8m), (bt, 3.4m), (td, 7.6m), (q7, 6.1m), (gv, 7.2m));
        Area(db, "Crescent Mall · Quận 7", "101 Tôn Dật Tiên, Tân Phú, Quận 7", (q7, 1.2m), (d1, 6.4m), (bt, 8.9m), (td, 12.3m), (gv, 13.0m));
        Area(db, "Đại học Tôn Đức Thắng · Quận 7", "19 Nguyễn Hữu Thọ, Tân Phong, Quận 7", (q7, 2.1m), (d1, 7.4m), (bt, 10.1m), (td, 13.8m), (gv, 14.0m));
        Area(db, "Đường Đồng Khởi · Quận 1", "Đồng Khởi, Bến Nghé, Quận 1", (d1, 1.2m), (bt, 2.9m), (td, 7.1m), (q7, 7.6m), (gv, 6.9m));

        // ---- accounts ----
        Staff(db, hasher, now, "Nguyễn Hoàng Phúc", "admin@saigonbite.vn", UserRole.Admin, null, adminPassword);
        Staff(db, hasher, now, "Lê Thị Thu", "kitchen.td@saigonbite.vn", UserRole.KitchenStaff, td, staffPassword);
        Staff(db, hasher, now, "Võ Minh Khoa", "kitchen.d1@saigonbite.vn", UserRole.KitchenStaff, d1, staffPassword);
        Staff(db, hasher, now, "Đặng Ngọc Hân", "kitchen.bt@saigonbite.vn", UserRole.KitchenStaff, bt, staffPassword);
        Staff(db, hasher, now, "Hồ Gia Bảo", "kitchen.q7@saigonbite.vn", UserRole.KitchenStaff, q7, staffPassword);
        Staff(db, hasher, now, "Phạm Văn An", "shipper.an@saigonbite.vn", UserRole.Shipper, null, staffPassword);
        Staff(db, hasher, now, "Trần Quốc Bình", "shipper.binh@saigonbite.vn", UserRole.Shipper, null, staffPassword);
        Staff(db, hasher, now, "Lý Thanh Cường", "shipper.cuong@saigonbite.vn", UserRole.Shipper, null, staffPassword);

        Local(db, hasher, now, "Trần Minh Anh", "0912345678", customerPassword);
        Tourist(db, hasher, now, "Emma Wilson", "GB4827193", "United Kingdom", "emma.wilson@example.com", customerPassword);
        foreach (var (name, phone) in new[]
        {
            ("Nguyễn Thảo Vy", "0901234561"), ("Lê Quang Huy", "0934567812"), ("Phan Bảo Ngọc", "0778123456"),
            ("Đỗ Đức Thịnh", "0356789012"), ("Bùi Khánh Linh", "0587654321"), ("Huỳnh Tấn Phát", "0812345670"),
            ("Mai Anh Thư", "0923456781"), ("Trương Gia Hưng", "0398765432")
        }) Local(db, hasher, now, name, phone, customerPassword);
        foreach (var (name, passport, nat, email) in new[]
        {
            ("Lucas Martin", "FR8812345", "France", "lucas.martin@example.com"),
            ("Mia Schneider", "DE5531902", "Germany", "mia.schneider@example.com"),
            ("Kenji Sato", "TK2284711", "Japan", "kenji.sato@example.com"),
            ("Olivia Brown", "US7740218", "United States", "olivia.brown@example.com")
        }) Tourist(db, hasher, now, name, passport, nat, email, customerPassword);

        // ---- vouchers and settings ----
        var today = DateOnly.FromDateTime(clock.VietnamNow);
        db.Vouchers.AddRange(
            new Voucher { Code = "WELCOME10", Type = VoucherType.Percent, Value = 10, MaxDiscount = 30_000, MinSubtotal = 150_000,
                          ValidFrom = today.AddDays(-60), ValidTo = today.AddDays(60) },
            new Voucher { Code = "GIAM20K", Type = VoucherType.Fixed, Value = 20_000, MinSubtotal = 100_000,
                          ValidFrom = today.AddDays(-30), ValidTo = today.AddDays(30) },
            new Voucher { Code = "TET2026", Type = VoucherType.Percent, Value = 15, MaxDiscount = 50_000, MinSubtotal = 200_000,
                          ValidFrom = today.AddDays(-90), ValidTo = today.AddDays(-30) },
            new Voucher { Code = "OLDCODE", Type = VoucherType.Fixed, Value = 30_000, MinSubtotal = 100_000,
                          ValidFrom = today.AddDays(-30), ValidTo = today.AddDays(30), IsActive = false });
        db.SystemSettings.Add(new SystemSetting { Key = SystemSetting.HeavyRain, Value = "off", UpdatedAtUtc = now });

        await db.SaveChangesAsync(ct);
    }

    private static MenuItem Item(string name, string nameEn, string description, decimal price, string image, bool available = true) =>
        new() { Name = name, NameEn = nameEn, Description = description, Price = price, ImageFile = image, IsAvailable = available };

    private static Hub Hub(string code, string name, string district, string address, int capacity, params Brand[] brands)
    {
        var hub = new Hub { Code = code, Name = name, District = district, Address = address, Capacity = capacity };
        foreach (var b in brands) hub.HubBrands.Add(new HubBrand { Brand = b });
        return hub;
    }

    private static void Area(SaigonBiteDbContext db, string name, string address, params (Hub Hub, decimal Km)[] distances)
    {
        var area = new DeliveryArea { Name = name, Address = address };
        foreach (var (hub, km) in distances) area.Distances.Add(new HubDistance { Hub = hub, DistanceKm = km });
        db.DeliveryAreas.Add(area);
    }

    private static void Staff(SaigonBiteDbContext db, PasswordHasher<User> hasher, DateTime now, string name, string email, UserRole role, Hub? hub, string password)
    {
        var u = new User { FullName = name, Email = email, Role = role, Hub = hub, CreatedAtUtc = now };
        u.PasswordHash = hasher.HashPassword(u, password);
        db.Users.Add(u);
    }

    private static void Local(SaigonBiteDbContext db, PasswordHasher<User> hasher, DateTime now, string name, string phone, string password)
    {
        var u = new LocalCustomer { FullName = name, PhoneNumber = phone, Role = UserRole.Customer, IsVerified = true, PreferredLanguage = "vi", CreatedAtUtc = now };
        u.PasswordHash = hasher.HashPassword(u, password);
        db.LocalCustomers.Add(u);
    }

    private static void Tourist(SaigonBiteDbContext db, PasswordHasher<User> hasher, DateTime now, string name, string passport, string nationality, string email, string password)
    {
        var u = new ForeignTourist
        {
            FullName = name, PassportNumber = passport, Nationality = nationality, Email = email,
            Role = UserRole.Customer, IsVerified = true, PreferredLanguage = "en", CreatedAtUtc = now
        };
        u.PasswordHash = hasher.HashPassword(u, password);
        db.ForeignTourists.Add(u);
    }
}
