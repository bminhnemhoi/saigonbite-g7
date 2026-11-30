using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Web.Infrastructure;

public sealed class GradingDemo(IConfiguration config, IDataProtectionProvider protection)
{
    public const string Claim = "sb:grading";
    public const string GrantCookie = "sb_grading";
    public const string FocusKey = "sb_grading_order";
    private string Code => config["Grading:Code"] ?? "";
    private DateTimeOffset EndsUtc => DateTimeOffset.TryParse(config["Grading:EndsUtc"],
        CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var value) ? value : default;

    public bool Enabled => config.GetValue<bool>("Grading:Enabled") && config.GetValue("Seed:DemoData", true);
    public bool CanUnlock => Enabled && Code.Length >= 24 && EndsUtc > DateTimeOffset.UtcNow;

    public sealed record Profile(string Key, UserRole Role, string Path)
    {
        public string Email => $"grading-{Key}@saigonbite.example";
    }

    public static readonly IReadOnlyList<Profile> Profiles =
    [
        new("local", UserRole.Customer, "/hubs"), new("tourist", UserRole.Customer, "/hubs"),
        new("kitchen", UserRole.KitchenStaff, "/kitchen"), new("admin", UserRole.Admin, "/admin"),
        new("shipper", UserRole.Shipper, "/shipper")
    ];

    public static string Label(string key, Lang lang) => key switch
    {
        "local" => lang["Khách nội địa", "Local customer"],
        "tourist" => lang["Khách du lịch", "Foreign tourist"],
        "kitchen" => lang["Bếp", "Kitchen"],
        "admin" => lang["Quản trị", "Admin"],
        "shipper" => lang["Shipper", "Rider"],
        _ => ""
    };

    private static byte[] Digest(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));

    private ITimeLimitedDataProtector Protector() =>
        protection.CreateProtector("SaigonBite.Grading", Convert.ToHexString(Digest(Code))).ToTimeLimitedDataProtector();

    public bool Unlock(HttpContext http, string? candidate)
    {
        if (!CanUnlock || candidate is null || candidate.Length > 256
            || !CryptographicOperations.FixedTimeEquals(Digest(Code), Digest(candidate))) return false;

        var until = EndsUtc;
        var token = Protector().Protect("grading", until);
        http.Response.Cookies.Append(GrantCookie, token, new CookieOptions
        {
            HttpOnly = true, Secure = http.Request.IsHttps, SameSite = SameSiteMode.Strict, Expires = until,
            IsEssential = true
        });
        return true;
    }

    public bool HasGrant(HttpContext http)
    {
        if (!CanUnlock || !http.Request.Cookies.TryGetValue(GrantCookie, out var token)) return false;
        try { return Protector().Unprotect(token) == "grading"; }
        catch (CryptographicException) { return false; }
    }

    public async Task PrepareAsync(SaigonBiteDbContext db, DateTime now)
    {
        if (!Enabled) return;
        var kitchen = await db.Hubs.SingleOrDefaultAsync(hub => hub.Code == "TD");
        if (kitchen is null) throw new InvalidOperationException("Grading requires the seeded TD hub.");
        var hasher = new PasswordHasher<User>();
        foreach (var profile in Profiles)
        {
            if (await db.Users.AnyAsync(user => user.Email == profile.Email)) continue;
            User user = profile.Key switch
            {
                "local" => new LocalCustomer { PhoneNumber = "0000000001", IsVerified = true },
                "tourist" => new ForeignTourist { PassportNumber = "SB-GRADE01", Nationality = "Demo", IsVerified = true },
                "kitchen" => new User { HubId = kitchen.Id },
                _ => new User()
            };
            user.Role = profile.Role;
            user.Email = profile.Email;
            user.FullName = profile.Key switch
            {
                "local" => "Khách nội địa demo", "tourist" => "Demo Tourist", "kitchen" => "Bếp Thủ Đức demo",
                "admin" => "Quản trị demo", _ => "Shipper demo"
            };
            user.CreatedAtUtc = now;
            user.PasswordHash = hasher.HashPassword(user, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
            db.Users.Add(user);
        }
        await db.SaveChangesAsync();
    }
}
