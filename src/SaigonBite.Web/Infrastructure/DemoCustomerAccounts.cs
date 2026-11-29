using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Web.Infrastructure;

public sealed class DemoCustomerAccounts(IConfiguration configuration)
{
    public const string LocalEmail = "demo-local@saigonbite.example";
    public const string TouristEmail = "demo-tourist@saigonbite.example";

    public string? Password { get; } = configuration["Demo:PublicCustomerPassword"];
    public bool IsAvailable { get; private set; }

    public async Task PrepareAsync(SaigonBiteDbContext db, DateTime createdAtUtc, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(Password)) return;

        var local = await db.Users.SingleOrDefaultAsync(user => user.Email == LocalEmail, ct);
        var tourist = await db.Users.SingleOrDefaultAsync(user => user.Email == TouristEmail, ct);
        var hasher = new PasswordHasher<User>();

        if (local is null)
        {
            var customer = new LocalCustomer
            {
                Email = LocalEmail, FullName = "Khách demo", PhoneNumber = "0000000000",
                CreatedAtUtc = createdAtUtc, IsVerified = true, Role = UserRole.Customer
            };
            customer.PasswordHash = hasher.HashPassword(customer, Password);
            db.LocalCustomers.Add(customer);
            local = customer;
        }

        if (tourist is null)
        {
            var customer = new ForeignTourist
            {
                Email = TouristEmail, FullName = "Demo Tourist", PassportNumber = "SB-DEMO01",
                Nationality = "Demo", PreferredLanguage = "en",
                CreatedAtUtc = createdAtUtc, IsVerified = true, Role = UserRole.Customer
            };
            customer.PasswordHash = hasher.HashPassword(customer, Password);
            db.ForeignTourists.Add(customer);
            tourist = customer;
        }

        await db.SaveChangesAsync(ct);
        IsAvailable = local is LocalCustomer localCustomer && tourist is ForeignTourist touristCustomer
            && CanSignIn(localCustomer, hasher, Password) && CanSignIn(touristCustomer, hasher, Password);
    }

    private static bool CanSignIn(Customer customer, PasswordHasher<User> hasher, string password) =>
        customer.IsActive && customer.IsVerified && customer.Role == UserRole.Customer
        && hasher.VerifyHashedPassword(customer, customer.PasswordHash, password) != PasswordVerificationResult.Failed;
}
