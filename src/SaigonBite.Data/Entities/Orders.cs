namespace SaigonBite.Data.Entities;

public class Order
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int HubId { get; set; }
    public Hub Hub { get; set; } = null!;

    public int? DeliveryAreaId { get; set; }
    public DeliveryArea? DeliveryArea { get; set; }
    public string DeliveryAddress { get; set; } = "";
    public decimal DistanceKm { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Placed;
    public PaymentMethod PaymentMethod { get; set; }
    public int? VoucherId { get; set; }
    public string? VoucherCode { get; set; }

    // Frozen at placement (BR17); every later re-price uses these values.
    public PriceSnapshot Snapshot { get; set; } = new();
    public PriceBreakdown Price { get; set; } = new();

    // Assigned by the System Admin when the order is Ready (A-01).
    public int? ShipperId { get; set; }
    public User? Shipper { get; set; }
    public bool CashConfirmed { get; set; }
    public string? CancelReason { get; set; }

    public DateTime PlacedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public List<OrderLine> Lines { get; set; } = new();
    public List<OrderStatusHistory> History { get; set; } = new();
    public Payment? Payment { get; set; }
}

public class PriceSnapshot
{
    public DateTime PlacedAtLocal { get; set; }

    // (Confirmed + Preparing) / capacity at placement, unrounded (A-06).
    public decimal HubLoad { get; set; }
    public bool HeavyRain { get; set; }
}

// Every step of BR10 is stored, so the price of an old order can always be explained.
public class PriceBreakdown
{
    public decimal Subtotal { get; set; }
    public decimal QuietKitchenDiscount { get; set; }
    public decimal VoucherDiscount { get; set; }
    public decimal FoodTotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal RushHourSurcharge { get; set; }
    public decimal RainSurcharge { get; set; }
    public decimal RawTotal { get; set; }
    public decimal Total { get; set; }
}

public class OrderLine
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int MenuItemId { get; set; }
    public MenuItem MenuItem { get; set; } = null!;
    public string ItemName { get; set; } = "";
    public string BrandCategory { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
}

public class Payment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; }
    public decimal Amount { get; set; }
    public decimal? AmountUsd { get; set; }
    public string? ProviderReference { get; set; }
    public string? CaptureId { get; set; }
    public string? RefundId { get; set; }
    public string? ApprovalUrl { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public DateTime? RefundedAtUtc { get; set; }
}

// Append-only audit trail (NFR6). The code has no update or delete path for these rows.
public class OrderStatusHistory
{
    public long Id { get; set; }
    public int OrderId { get; set; }
    public OrderStatus? FromStatus { get; set; }
    public OrderStatus ToStatus { get; set; }
    public int? ActorUserId { get; set; }
    public UserRole? ActorRole { get; set; }
    public string ActorName { get; set; } = "";
    public DateTime AtLocal { get; set; }
    public DateTime AtUtc { get; set; }
    public string? Note { get; set; }
}
