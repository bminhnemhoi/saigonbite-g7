namespace SaigonBite.Data.Entities;

public class Hub
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string District { get; set; } = "";
    public string Address { get; set; } = "";

    // Whole number of concurrent orders the kitchen can handle (BR8).
    public int Capacity { get; set; }

    // Soft-delete (A-07): an inactive hub takes no orders but stays in history and R2.
    public bool IsActive { get; set; } = true;
    public DateTime? DeactivatedAtUtc { get; set; }

    public List<HubBrand> HubBrands { get; set; } = new();
    public List<HubDistance> Distances { get; set; } = new();
}

public class Brand
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Tagline { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public List<MenuItem> Items { get; set; } = new();
    public List<HubBrand> HubBrands { get; set; } = new();
}

public class HubBrand
{
    public int HubId { get; set; }
    public Hub Hub { get; set; } = null!;
    public int BrandId { get; set; }
    public Brand Brand { get; set; } = null!;
}

public class MenuItem
{
    public int Id { get; set; }
    public int BrandId { get; set; }
    public Brand Brand { get; set; } = null!;
    public string Name { get; set; } = "";
    public string NameEn { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public string? ImageFile { get; set; }
}

// The specification allows a stored or simulated distance. SaigonBite stores the road distance
// from every hub to a set of delivery areas.
public class DeliveryArea
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public List<HubDistance> Distances { get; set; } = new();
}

public class HubDistance
{
    public int HubId { get; set; }
    public Hub Hub { get; set; } = null!;
    public int DeliveryAreaId { get; set; }
    public DeliveryArea DeliveryArea { get; set; } = null!;
    public decimal DistanceKm { get; set; }
}

public class Voucher
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public VoucherType Type { get; set; }
    public decimal Value { get; set; }
    public decimal? MaxDiscount { get; set; }
    public decimal MinSubtotal { get; set; }

    // Both dates inclusive, Vietnam local date (A-05).
    public DateOnly ValidFrom { get; set; }
    public DateOnly ValidTo { get; set; }
    public bool IsActive { get; set; } = true;
}

public class SystemSetting
{
    public const string HeavyRain = "HeavyRain";

    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; }
    public int? UpdatedByUserId { get; set; }
}
