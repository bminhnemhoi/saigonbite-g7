using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Business.Setup;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Tests.Support;

// SQLite in memory cannot generate SQL Server rowversion values; everything else maps the same way.
public sealed class SqliteDbContext : SaigonBiteDbContext
{
    public SqliteDbContext(DbContextOptions options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<Order>().Property(o => o.RowVersion).IsConcurrencyToken(false).ValueGeneratedNever();
    }
}

// A fresh database per test, seeded with the same demo catalogue as the application (no order history).
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _conn;

    public TestDb(IClock clock, bool seed = true)
    {
        _conn = new SqliteConnection("DataSource=:memory:");
        _conn.Open();
        var options = new DbContextOptionsBuilder<SaigonBiteDbContext>().UseSqlite(_conn).Options;
        Db = new SqliteDbContext(options);
        Db.Database.EnsureCreated();
        if (seed) CatalogSeeder.SeedAsync(Db, clock).GetAwaiter().GetResult();
    }

    public SaigonBiteDbContext Db { get; }

    public Hub Hub(string code) => Db.Hubs.Include(h => h.HubBrands).Single(h => h.Code == code);
    public MenuItem Item(string name) => Db.MenuItems.Include(i => i.Brand).Single(i => i.Name == name);
    public DeliveryArea Area(string startsWith) => Db.DeliveryAreas.AsEnumerable().First(a => a.Name.StartsWith(startsWith));
    public LocalCustomer Local => Db.LocalCustomers.Single(c => c.PhoneNumber == "0912345678");
    public ForeignTourist Tourist => Db.ForeignTourists.Single(c => c.PassportNumber == "GB4827193");
    public User Staff(string email) => Db.Users.Single(u => u.Email == email);

    // Puts n orders of the hub in Confirmed so the hub has a chosen load.
    public void FillHub(string code, int confirmed)
    {
        var hub = Hub(code);
        var customer = Local;
        for (var i = 0; i < confirmed; i++)
            Db.Orders.Add(new Order
            {
                Code = $"FILL-{code}-{Guid.NewGuid():N}"[..20], Customer = customer, HubId = hub.Id, Status = OrderStatus.Confirmed,
                PaymentMethod = PaymentMethod.CashOnDelivery, DeliveryAddress = "-", PlacedAtUtc = DateTime.UtcNow
            });
        Db.SaveChanges();
    }

    public void Dispose()
    {
        Db.Dispose();
        _conn.Dispose();
    }
}
