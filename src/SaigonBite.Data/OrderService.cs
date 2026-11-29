using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SaigonBite.Business;

namespace SaigonBite.Data;

public sealed record LineRequest(int ItemId, int Quantity);
public sealed record CheckoutRequest(
    int HubId, string Address, int ZoneId, string? VoucherCode, PaymentMethod Method, IReadOnlyList<LineRequest> Lines);
public sealed record HubOption(KitchenHub Hub, decimal Load, decimal DistanceKm);
public sealed record DeliveryZone(int Id, string Name, double Latitude, double Longitude);
public sealed record Revenue(decimal Total, int Orders, IReadOnlyDictionary<string, decimal> ByCategory,
    IReadOnlyDictionary<PaymentMethod, decimal> ByPayment);

public sealed class OrderService(
    SaigonBiteDbContext db, IEnumerable<IPaymentStrategy> strategies, PayPalSandboxStrategy paypal, TimeProvider clock)
{
    public static IReadOnlyList<DeliveryZone> Zones { get; } =
    [
        new(1, "Quận 1 · Bến Thành", 10.7725, 106.6980),
        new(2, "Bình Thạnh · Landmark 81", 10.7948, 106.7219),
        new(3, "Thủ Đức · Thảo Điền", 10.8053, 106.7401)
    ];

    public async Task<IReadOnlyList<HubOption>> HubsAsync(int zoneId, CancellationToken ct)
    {
        DeliveryZone zone = Zones.SingleOrDefault(zone => zone.Id == zoneId)
            ?? throw new OrderRuleException("FR34", "Choose a delivery area.");
        var hubs = await db.Hubs.Where(hub => hub.Active && hub.Capacity > 0).OrderBy(hub => hub.Id).ToListAsync(ct);
        var loads = await db.Orders.Where(order => order.Status == OrderStatus.Confirmed || order.Status == OrderStatus.Preparing)
            .GroupBy(order => order.HubId).Select(group => new { HubId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.HubId, group => group.Count, ct);
        return hubs.Select(hub => new HubOption(hub, (decimal)loads.GetValueOrDefault(hub.Id) / hub.Capacity,
            Distance(hub, zone))).ToArray();
    }

    public async Task<(OrderDetails Details, CustomerType CustomerType)> QuoteAsync(
        AppUser user, CheckoutRequest request, OrderDetails? previous, CancellationToken ct)
    {
        if (user.OrderRole != OrderRole.Customer)
            throw new UnauthorizedAccessException();
        PriceSnapshot snapshot;
        if (previous is null)
        {
            HubOption hub = (await HubsAsync(request.ZoneId, ct)).SingleOrDefault(option => option.Hub.Id == request.HubId)
                ?? throw new OrderRuleException("BR8", "Choose an active kitchen.");
            bool rain = await db.OrderSettings.AnyAsync(settings => settings.HeavyRain, ct);
            snapshot = new PriceSnapshot(clock.GetUtcNow(), hub.Load, rain, hub.DistanceKm);
        }
        else
        {
            snapshot = previous.Snapshot;
        }

        if (request.Lines.Count is < 1 or > 30
            || request.Lines.Select(line => line.ItemId).Distinct().Count() != request.Lines.Count)
            throw new OrderRuleException("BR12", "Choose 1–30 distinct menu items.");
        int[] ids = request.Lines.Select(line => line.ItemId).ToArray();
        var items = await db.Catalog.Where(item => item.HubId == request.HubId && item.Available && ids.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, ct);
        if (items.Count != ids.Length)
            throw new OrderRuleException("BR12", "Some items are unavailable at this kitchen.");
        List<OrderLine> lines = request.Lines.Select(line =>
        {
            CatalogItem item = items[line.ItemId];
            OrderLine? original = previous?.Lines.SingleOrDefault(original => original.ItemId == item.Id);
            return new OrderLine(item.Id, original?.Name ?? item.Name, original?.BrandCategory ?? item.BrandCategory,
                original?.UnitPrice ?? item.Price, line.Quantity);
        }).ToList();

        string? code = request.VoucherCode?.Trim().ToUpperInvariant();
        Voucher? voucher = previous is null && !string.IsNullOrEmpty(code)
            ? await db.Vouchers.SingleOrDefaultAsync(voucher => voucher.Code == code, ct)
            : previous?.Voucher;
        PriceBreakdown price = PricingService.Quote(lines, snapshot, voucher, previous is not null);
        if (!string.IsNullOrEmpty(code) && voucher is null)
            price = price with { VoucherRejection = "Voucher not found." };
        PricingService.ValidatePayment(user.CustomerType, request.Method, price.Total);

        return (new OrderDetails(lines, snapshot, voucher, price, new PaymentRecord(request.Method, PaymentStatus.Pending),
            previous?.History ?? [], code), user.CustomerType);
    }

    public IQueryable<Order> VisibleOrders(OrderActor actor) => actor.Role switch
    {
        OrderRole.Customer => db.Orders.Where(order => order.CustomerId == actor.Id),
        OrderRole.Kitchen => db.Orders.Where(order => order.HubId == actor.HubId),
        OrderRole.Shipper => db.Orders.Where(order => order.ShipperId == actor.Id),
        OrderRole.Admin => db.Orders,
        _ => throw new UnauthorizedAccessException()
    };

    public async Task<Order> GetAsync(Guid id, OrderActor actor, CancellationToken ct)
    {
        Order order = await db.Orders.SingleOrDefaultAsync(order => order.Id == id, ct)
            ?? throw new KeyNotFoundException("Order not found.");
        if (!OrderStateMachine.CanRead(actor, order.CustomerId, order.HubId, order.ShipperId))
            throw new UnauthorizedAccessException();
        return order;
    }

    public async Task<Order> PlaceAsync(Guid id, AppUser user, CheckoutRequest request, Uri returnUrl, Uri cancelUrl, CancellationToken ct)
    {
        await using IDbContextTransaction transaction = await BeginAsync(ct);
        Order? existing = await db.Orders.SingleOrDefaultAsync(order => order.Id == id, ct);
        if (existing is not null)
        {
            if (existing.CustomerId != user.Id)
                throw new UnauthorizedAccessException();
            return existing;
        }
        if (string.IsNullOrWhiteSpace(request.Address) || request.Address.Length > 300)
            throw new OrderRuleException("FR34", "Enter a delivery address or hotel and room number (up to 300 characters).");
        var (details, _) = await QuoteAsync(user, request, null, ct);
        StatusEntry start = OrderStateMachine.Start(Actor(user), details.Snapshot.PlacedAt);
        Order order = new()
        {
            Id = id,
            CustomerId = user.Id,
            HubId = request.HubId,
            Address = request.Address.Trim(),
            PlacedUtc = details.Snapshot.PlacedAt.UtcDateTime
        };
        PaymentRecord payment = await Strategy(request.Method).StartAsync(id, details.Price.Total, returnUrl, cancelUrl, ct);
        order.SaveDetails(details with { Payment = payment, History = [start] });
        db.Orders.Add(order);
        await SaveAsync(transaction, ct);
        return order;
    }

    public async Task<Order> EditAsync(Guid id, AppUser user, CheckoutRequest request, Uri returnUrl, Uri cancelUrl, CancellationToken ct)
    {
        await using IDbContextTransaction transaction = await BeginAsync(ct);
        Order order = await GetAsync(id, Actor(user), ct);
        if (user.OrderRole != OrderRole.Customer || order.Status != OrderStatus.Placed)
            throw new OrderRuleException("BR17", "Only the customer can edit a Placed order.");
        OrderDetails existing = order.ReadDetails();
        if (existing.PaymentToRefund is not null)
            throw new OrderRuleException("FR36", "Complete the pending PayPal payment change before editing again.");
        var (edited, _) = await QuoteAsync(user, request with { HubId = order.HubId, VoucherCode = existing.VoucherCode }, existing, ct);
        PaymentRecord payment = existing.Payment;
        PaymentRecord? earlierPayment = null;
        List<PaymentRecord> replaced = existing.ReplacedPayments ?? [];
        if (request.Method != payment.Method || edited.Price.Total != existing.Price.Total)
        {
            Guid operation = order.Version;
            PaymentRecord replacement = await Strategy(request.Method).StartAsync(
                operation, edited.Price.Total, returnUrl, cancelUrl, ct);
            if (payment.Status == PaymentStatus.Paid && replacement.Method == PaymentMethod.PayPal)
                earlierPayment = payment;
            else
                replaced.Add(await ClosePaymentAsync(order.Id, payment, ct));

            payment = replacement;
        }
        order.SaveDetails(edited with
        {
            Payment = payment,
            PaymentToRefund = earlierPayment,
            ReplacedPayments = replaced
        });
        await SaveAsync(transaction, ct);
        return order;
    }

    public async Task CaptureAsync(Guid id, AppUser user, string token, CancellationToken ct)
    {
        await using (IDbContextTransaction transaction = await BeginAsync(ct))
        {
            Order order = await GetAsync(id, Actor(user), ct);
            OrderDetails details = order.ReadDetails();
            if (user.Id != order.CustomerId || details.Payment.Method != PaymentMethod.PayPal
                || details.Payment.Status is PaymentStatus.Refunded or PaymentStatus.Voided)
                throw new OrderRuleException("FR36", "This checkout is no longer payable.");
            Guid operation = PaymentOperation(details.Payment.ExternalOrderId);
            PaymentRecord payment = await paypal.CaptureAsync(operation, details.Payment, token, ct);
            order.SaveDetails(details with { Payment = payment });
            await SaveAsync(transaction, ct);
            if (details.PaymentToRefund is null)
                return;
        }

        db.ChangeTracker.Clear();
        await using IDbContextTransaction refundTransaction = await BeginAsync(ct);
        Order updated = await GetAsync(id, Actor(user), ct);
        OrderDetails current = updated.ReadDetails();
        if (current.PaymentToRefund is not null)
        {
            PaymentRecord refund = await ClosePaymentAsync(id, current.PaymentToRefund, ct);
            updated.SaveDetails(current with
            {
                PaymentToRefund = null,
                ReplacedPayments = [.. current.ReplacedPayments ?? [], refund]
            });
        }
        await SaveAsync(refundTransaction, ct);
    }

    public async Task AssignAsync(Guid id, OrderActor actor, string shipperId, CancellationToken ct)
    {
        if (actor.Role != OrderRole.Admin)
            throw new UnauthorizedAccessException();
        await using IDbContextTransaction transaction = await BeginAsync(ct);
        Order order = await GetAsync(id, actor, ct);
        if (order.Status != OrderStatus.Ready)
            throw new OrderRuleException("FR33", "A shipper can only be assigned to a Ready order.");
        bool active = await db.Users.AnyAsync(user => user.Id == shipperId && user.Active && user.OrderRole == OrderRole.Shipper, ct);
        bool busy = await db.Orders.AnyAsync(order => order.ShipperId == shipperId && order.Status == OrderStatus.OutForDelivery, ct);
        if (!active || busy)
            throw new OrderRuleException("FR33", "Choose an available shipper.");
        order.ShipperId = shipperId;
        order.SaveDetails(order.ReadDetails());
        await SaveAsync(transaction, ct);
    }

    public async Task TransitionAsync(Guid id, OrderActor actor, OrderStatus next, bool cashCollected, string? reason, CancellationToken ct)
    {
        await using IDbContextTransaction transaction = await BeginAsync(ct);
        Order order = await GetAsync(id, actor, ct);
        OrderDetails details = order.ReadDetails();
        PaymentRecord payment = details.Payment;
        StatusEntry entry = OrderStateMachine.Transition(order.Status, next, actor, order.CustomerId, order.HubId,
            order.ShipperId, payment.Method, payment.Status, clock.GetUtcNow(), cashCollected, reason);
        if (next == OrderStatus.Confirmed && details.PaymentToRefund is not null)
            throw new OrderRuleException("FR36", "The customer must finish the payment change before the kitchen can accept this order.");
        if (next == OrderStatus.OutForDelivery && await db.Orders.AnyAsync(other => other.Id != id
            && other.ShipperId == actor.Id && other.Status == OrderStatus.OutForDelivery, ct))
            throw new OrderRuleException("FR33", "Finish your current delivery before starting another.");

        if (next is OrderStatus.Cancelled or OrderStatus.Failed)
        {
            payment = await ClosePaymentAsync(order.Id, payment, ct);
            if (details.PaymentToRefund is not null)
            {
                PaymentRecord refund = await ClosePaymentAsync(order.Id, details.PaymentToRefund, ct);
                details = details with { PaymentToRefund = null, ReplacedPayments = [.. details.ReplacedPayments ?? [], refund] };
            }
        }
        else if (next == OrderStatus.Delivered && payment.Method == PaymentMethod.Cod)
        {
            payment = payment with { Status = PaymentStatus.Paid };
        }
        order.SaveDetails(details with { Payment = payment, History = [.. details.History, entry] });
        await SaveAsync(transaction, ct);
    }

    public async Task<Revenue> RevenueAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        if (from > to || from == DateOnly.MinValue || to == DateOnly.MaxValue)
            throw new OrderRuleException("FR25", "Choose a valid date range.");
        DateTime start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7)).UtcDateTime;
        DateTime end = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7)).UtcDateTime;
        List<Order> orders = await db.Orders.Where(order => order.PlacedUtc >= start && order.PlacedUtc < end
            && order.Status != OrderStatus.Cancelled && order.Status != OrderStatus.Failed).ToListAsync(ct);

        Dictionary<string, decimal> categories = new();
        Dictionary<PaymentMethod, decimal> payments = new();
        decimal total = 0;
        foreach (Order order in orders)
        {
            OrderDetails details = order.ReadDetails();
            decimal amount = details.Price.Total;
            total += amount;
            payments[details.Payment.Method] = payments.GetValueOrDefault(details.Payment.Method) + amount;
            var groups = details.Lines.GroupBy(line => line.BrandCategory).OrderBy(group => group.Key).ToArray();
            decimal cumulative = 0;
            decimal allocated = 0;
            foreach (var group in groups)
            {
                cumulative += group.Sum(line => line.UnitPrice * line.Quantity);
                decimal runningAllocation = Math.Round(amount * cumulative / details.Price.Subtotal, MidpointRounding.AwayFromZero);
                categories[group.Key] = categories.GetValueOrDefault(group.Key) + runningAllocation - allocated;
                allocated = runningAllocation;
            }
        }
        return new Revenue(total, orders.Count, categories, payments);
    }

    public static OrderActor Actor(AppUser user) => new(user.Id, user.OrderRole, user.HubId);

    private Task<PaymentRecord> ClosePaymentAsync(Guid orderId, PaymentRecord payment, CancellationToken ct)
        => payment.Status == PaymentStatus.Paid
            ? Strategy(payment.Method).RefundAsync(PaymentOperation(payment.CaptureId ?? orderId.ToString()), payment, ct)
            : Task.FromResult(payment with { Status = PaymentStatus.Voided, ApprovalUrl = null });

    private IPaymentStrategy Strategy(PaymentMethod method) => strategies.Single(strategy => strategy.Method == method);
    private Task<IDbContextTransaction> BeginAsync(CancellationToken ct) => db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

    private async Task SaveAsync(IDbContextTransaction transaction, CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static Guid PaymentOperation(string? reference)
    {
        if (string.IsNullOrEmpty(reference))
            throw new OrderRuleException("FR36", "The payment reference is missing.");
        byte[] hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(reference));
        return new Guid(hash.AsSpan(0, 16));
    }

    private static decimal Distance(KitchenHub hub, DeliveryZone zone)
    {
        const double radians = Math.PI / 180;
        double latitude = (double)hub.Latitude * radians;
        double target = zone.Latitude * radians;
        double a = Math.Pow(Math.Sin((target - latitude) / 2), 2)
            + Math.Cos(latitude) * Math.Cos(target) * Math.Pow(Math.Sin((zone.Longitude - (double)hub.Longitude) * radians / 2), 2);
        return Math.Round((decimal)(6371 * 2 * Math.Asin(Math.Min(1, Math.Sqrt(a)))), 2);
    }
}
