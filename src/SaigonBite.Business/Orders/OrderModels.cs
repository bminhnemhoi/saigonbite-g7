using SaigonBite.Business.Hubs;
using SaigonBite.Business.Payments;
using SaigonBite.Business.Pricing;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Orders;

public sealed record CartLineInput(int MenuItemId, int Quantity);

public sealed class CheckoutRequest
{
    public int CustomerId { get; init; }
    public int HubId { get; init; }
    public int DeliveryAreaId { get; init; }
    public string AddressNote { get; init; } = "";
    public IReadOnlyList<CartLineInput> Lines { get; init; } = Array.Empty<CartLineInput>();
    public string? VoucherCode { get; init; }
}

public sealed record PreviewLine(MenuItem Item, int Quantity, decimal LineTotal);

public sealed class CheckoutPreview
{
    public Hub Hub { get; init; } = null!;
    public DeliveryArea Area { get; init; } = null!;
    public decimal DistanceKm { get; init; }
    public HubLoadInfo Load { get; init; } = null!;
    public bool HeavyRain { get; init; }
    public DateTime PricedAtLocal { get; init; }
    public PriceQuote Quote { get; init; } = null!;
    public IReadOnlyList<PreviewLine> Lines { get; init; } = Array.Empty<PreviewLine>();
    public CustomerType CustomerType { get; init; }
    public IReadOnlyList<IPaymentStrategy> Methods { get; init; } = Array.Empty<IPaymentStrategy>();
    public IReadOnlyList<IPaymentStrategy> AllMethods { get; init; } = Array.Empty<IPaymentStrategy>();
    public bool CashOnDeliveryAllowed { get; init; }
}

public sealed record PlaceOrderResult(int OrderId, string Code, string? RedirectUrl);
