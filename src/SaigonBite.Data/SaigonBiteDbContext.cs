using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Business;

namespace SaigonBite.Data;

public sealed class AppUser : IdentityUser
{
    public OrderRole OrderRole { get; set; }
    public CustomerType CustomerType { get; set; }
    public int? HubId { get; set; }
    public bool Active { get; set; } = true;
}

public sealed class KitchenHub
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Capacity { get; set; }
    public bool Active { get; set; } = true;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
}

public sealed class CatalogItem
{
    public int Id { get; set; }
    public int HubId { get; set; }
    public string Name { get; set; } = "";
    public string BrandCategory { get; set; } = "";
    public decimal Price { get; set; }
    public bool Available { get; set; } = true;
    public string? ImageFile { get; set; }
}

public sealed class OrderSettings
{
    public int Id { get; set; } = 1;
    public bool HeavyRain { get; set; }
}

public sealed class Order
{
    public Guid Id { get; set; }
    public string CustomerId { get; set; } = "";
    public int HubId { get; set; }
    public string? ShipperId { get; set; }
    public string Address { get; set; } = "";
    public OrderStatus Status { get; private set; }
    public DateTime PlacedUtc { get; set; }
    public Guid Version { get; private set; } = Guid.NewGuid();
    public string DetailsJson { get; private set; } = "";
    public string Code => $"SB-{Id:N}"[..15].ToUpperInvariant();

    public OrderDetails ReadDetails() => JsonSerializer.Deserialize<OrderDetails>(DetailsJson)
        ?? throw new InvalidOperationException("The order details are missing.");

    public void SaveDetails(OrderDetails details)
    {
        Status = details.History[^1].Status;
        DetailsJson = JsonSerializer.Serialize(details);
        Version = Guid.NewGuid();
    }
}

public sealed record OrderDetails(
    List<OrderLine> Lines, PriceSnapshot Snapshot, Voucher? Voucher, PriceBreakdown Price,
    PaymentRecord Payment, List<StatusEntry> History, string? VoucherCode,
    PaymentRecord? PaymentToRefund = null, List<PaymentRecord>? ReplacedPayments = null);

public sealed class SaigonBiteDbContext(DbContextOptions<SaigonBiteDbContext> options)
    : IdentityDbContext<AppUser>(options)
{
    public DbSet<KitchenHub> Hubs => Set<KitchenHub>();
    public DbSet<CatalogItem> Catalog => Set<CatalogItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderSettings> OrderSettings => Set<OrderSettings>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Voucher>().HasKey(voucher => voucher.Code);
        builder.Entity<Voucher>().Property(voucher => voucher.Amount).HasPrecision(19, 4);
        builder.Entity<Voucher>().Property(voucher => voucher.MaximumDiscount).HasPrecision(19, 4);
        builder.Entity<Voucher>().Property(voucher => voucher.MinimumSubtotal).HasPrecision(19, 4);
        builder.Entity<KitchenHub>().Property(hub => hub.Id).ValueGeneratedNever();
        builder.Entity<KitchenHub>().Property(hub => hub.Latitude).HasPrecision(9, 6);
        builder.Entity<KitchenHub>().Property(hub => hub.Longitude).HasPrecision(9, 6);
        builder.Entity<CatalogItem>().Property(item => item.Price).HasPrecision(19, 4);
        builder.Entity<CatalogItem>().HasOne<KitchenHub>().WithMany().HasForeignKey(item => item.HubId);
        builder.Entity<Order>().Property(order => order.Version).IsConcurrencyToken();
        builder.Entity<Order>().HasIndex(order => new { order.HubId, order.Status });
        builder.Entity<Order>().HasIndex(order => new { order.ShipperId, order.Status });
        builder.Entity<Order>().HasIndex(order => order.PlacedUtc);
        builder.Entity<Order>().HasOne<KitchenHub>().WithMany().HasForeignKey(order => order.HubId).OnDelete(DeleteBehavior.Restrict);
    }
}
