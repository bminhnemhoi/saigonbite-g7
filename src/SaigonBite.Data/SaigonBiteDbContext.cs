using Microsoft.EntityFrameworkCore;
using SaigonBite.Data.Entities;

namespace SaigonBite.Data;

public class SaigonBiteDbContext : DbContext
{
    public SaigonBiteDbContext(DbContextOptions<SaigonBiteDbContext> options) : base(options) { }

    // Lets the unit tests derive a SQLite context (SQLite cannot generate rowversion values).
    protected SaigonBiteDbContext(DbContextOptions options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<LocalCustomer> LocalCustomers => Set<LocalCustomer>();
    public DbSet<ForeignTourist> ForeignTourists => Set<ForeignTourist>();
    public DbSet<Hub> Hubs => Set<Hub>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<HubBrand> HubBrands => Set<HubBrand>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<DeliveryArea> DeliveryAreas => Set<DeliveryArea>();
    public DbSet<HubDistance> HubDistances => Set<HubDistance>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // ---- accounts: table-per-type (BR18) ----
        b.Entity<User>(e =>
        {
            e.UseTptMappingStrategy();
            e.ToTable("Users");
            e.Property(x => x.FullName).HasMaxLength(120);
            e.Property(x => x.Email).HasMaxLength(160);
            e.Property(x => x.PasswordHash).HasMaxLength(200);
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
            e.HasOne(x => x.Hub).WithMany().HasForeignKey(x => x.HubId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<Customer>(e =>
        {
            e.ToTable("Customers");
            e.Property(x => x.PreferredLanguage).HasMaxLength(2);
            e.Property(x => x.VerificationCodeHash).HasMaxLength(200);
        });
        b.Entity<LocalCustomer>(e =>
        {
            e.ToTable("LocalCustomerProfiles");
            e.Property(x => x.PhoneNumber).HasMaxLength(10).IsRequired();
            e.HasIndex(x => x.PhoneNumber).IsUnique();
        });
        b.Entity<ForeignTourist>(e =>
        {
            e.ToTable("TouristProfiles");
            e.Property(x => x.PassportNumber).HasMaxLength(9).IsRequired();
            e.Property(x => x.Nationality).HasMaxLength(60);
            e.HasIndex(x => x.PassportNumber).IsUnique();
        });

        // ---- hubs and catalogue ----
        b.Entity<Hub>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(10);
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.District).HasMaxLength(60);
            e.Property(x => x.Address).HasMaxLength(200);
            e.HasIndex(x => x.Code).IsUnique();
        });
        b.Entity<Brand>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(10);
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Category).HasMaxLength(60);
            e.Property(x => x.Tagline).HasMaxLength(160);
        });
        b.Entity<HubBrand>(e =>
        {
            e.HasKey(x => new { x.HubId, x.BrandId });
            e.HasOne(x => x.Hub).WithMany(h => h.HubBrands).HasForeignKey(x => x.HubId);
            e.HasOne(x => x.Brand).WithMany(br => br.HubBrands).HasForeignKey(x => x.BrandId);
        });
        b.Entity<MenuItem>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.NameEn).HasMaxLength(100);
            e.Property(x => x.Description).HasMaxLength(240);
            e.Property(x => x.ImageFile).HasMaxLength(100);
            e.Property(x => x.Price).HasPrecision(12, 0);
        });
        b.Entity<DeliveryArea>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.Address).HasMaxLength(200);
        });
        b.Entity<HubDistance>(e =>
        {
            e.HasKey(x => new { x.HubId, x.DeliveryAreaId });
            e.Property(x => x.DistanceKm).HasPrecision(5, 2);
            e.HasOne(x => x.Hub).WithMany(h => h.Distances).HasForeignKey(x => x.HubId);
            e.HasOne(x => x.DeliveryArea).WithMany(a => a.Distances).HasForeignKey(x => x.DeliveryAreaId);
        });
        b.Entity<Voucher>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(30);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Value).HasPrecision(12, 2);
            e.Property(x => x.MaxDiscount).HasPrecision(12, 0);
            e.Property(x => x.MinSubtotal).HasPrecision(12, 0);
            e.HasIndex(x => x.Code).IsUnique();
        });
        b.Entity<SystemSetting>(e =>
        {
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(40);
            e.Property(x => x.Value).HasMaxLength(200);
        });

        // ---- orders ----
        b.Entity<Order>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.DeliveryAddress).HasMaxLength(240);
            e.Property(x => x.DistanceKm).HasPrecision(5, 2);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.VoucherCode).HasMaxLength(30);
            e.Property(x => x.CancelReason).HasMaxLength(240);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Hub).WithMany().HasForeignKey(x => x.HubId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Shipper).WithMany().HasForeignKey(x => x.ShipperId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DeliveryArea).WithMany().HasForeignKey(x => x.DeliveryAreaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Voucher>().WithMany().HasForeignKey(x => x.VoucherId).OnDelete(DeleteBehavior.Restrict);

            // Load is counted on every checkout; reports filter by placement date.
            e.HasIndex(x => new { x.HubId, x.Status });
            e.HasIndex(x => x.PlacedAtUtc);

            e.OwnsOne(x => x.Snapshot, s =>
            {
                s.Property(p => p.PlacedAtLocal).HasColumnName("SnapPlacedAtLocal");
                s.Property(p => p.HubLoad).HasColumnName("SnapHubLoad").HasPrecision(9, 6);
                s.Property(p => p.HeavyRain).HasColumnName("SnapHeavyRain");
            });
            e.OwnsOne(x => x.Price, p =>
            {
                p.Property(v => v.Subtotal).HasColumnName("S").HasPrecision(14, 2);
                p.Property(v => v.QuietKitchenDiscount).HasColumnName("Q").HasPrecision(14, 2);
                p.Property(v => v.VoucherDiscount).HasColumnName("V").HasPrecision(14, 2);
                p.Property(v => v.FoodTotal).HasColumnName("F").HasPrecision(14, 2);
                p.Property(v => v.DeliveryFee).HasColumnName("D").HasPrecision(14, 2);
                p.Property(v => v.RushHourSurcharge).HasColumnName("R").HasPrecision(14, 2);
                p.Property(v => v.RainSurcharge).HasColumnName("R2").HasPrecision(14, 2);
                p.Property(v => v.RawTotal).HasColumnName("RawTotal").HasPrecision(14, 2);
                p.Property(v => v.Total).HasColumnName("Total").HasPrecision(12, 0);
            });
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.OrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.History).WithOne().HasForeignKey(h => h.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Payment).WithOne(p => p.Order).HasForeignKey<Payment>(p => p.OrderId);
        });
        b.Entity<OrderLine>(e =>
        {
            e.Property(x => x.ItemName).HasMaxLength(100);
            e.Property(x => x.BrandCategory).HasMaxLength(60);
            e.Property(x => x.UnitPrice).HasPrecision(12, 0);
            e.Property(x => x.LineTotal).HasPrecision(14, 0);
            e.HasOne(x => x.MenuItem).WithMany().HasForeignKey(x => x.MenuItemId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<Payment>(e =>
        {
            e.Property(x => x.Method).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Amount).HasPrecision(12, 0);
            e.Property(x => x.AmountUsd).HasPrecision(10, 2);
            e.Property(x => x.ProviderReference).HasMaxLength(60);
            e.Property(x => x.CaptureId).HasMaxLength(60);
            e.Property(x => x.RefundId).HasMaxLength(60);
            e.Property(x => x.ApprovalUrl).HasMaxLength(400);
            e.Property(x => x.FailureReason).HasMaxLength(240);
        });
        b.Entity<OrderStatusHistory>(e =>
        {
            e.ToTable("OrderStatusHistory");
            e.Property(x => x.FromStatus).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ToStatus).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ActorRole).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ActorName).HasMaxLength(120);
            e.Property(x => x.Note).HasMaxLength(240);
            e.HasIndex(x => new { x.OrderId, x.ToStatus });
        });
    }
}
