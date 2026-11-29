using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaigonBite.Business.Catalog;
using SaigonBite.Business.Common;
using SaigonBite.Business.Hubs;
using SaigonBite.Business.Payments;
using SaigonBite.Business.Payments.VnPay;
using SaigonBite.Business.Pricing;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Orders;

public interface IOrderService
{
    Task<CheckoutPreview> PreviewAsync(CheckoutRequest request, CancellationToken ct = default);
    Task<PlaceOrderResult> PlaceAsync(CheckoutRequest request, PaymentMethod method, Func<Order, PaymentContext> context, CancellationToken ct = default);
    Task<Order> CompleteApprovalAsync(int orderId, Actor customer, CancellationToken ct = default);
    Task AbandonApprovalAsync(int orderId, Actor customer, string reason, CancellationToken ct = default);
    Task<string> ApplyVnPayNotificationAsync(VnPayNotification notification, CancellationToken ct = default);

    Task<IReadOnlyList<Order>> ListForCustomerAsync(int customerId, CancellationToken ct = default);
    Task<Order> GetAsync(int orderId, Actor actor, CancellationToken ct = default);

    Task<CheckoutPreview> PreviewEditAsync(int orderId, Actor customer, IReadOnlyList<CartLineInput> lines, CancellationToken ct = default);
    Task EditAsync(int orderId, Actor customer, IReadOnlyList<CartLineInput> lines, PaymentMethod? newMethod, CancellationToken ct = default);
    Task CancelAsync(int orderId, Actor actor, string? reason, CancellationToken ct = default);

    Task MoveAsync(int orderId, OrderStatus to, Actor actor, string? note = null, CancellationToken ct = default);
    Task ConfirmCashAsync(int orderId, Actor shipper, CancellationToken ct = default);
    Task AssignShipperAsync(int orderId, int shipperId, Actor admin, CancellationToken ct = default);

    Task<IReadOnlyList<Order>> KitchenBoardAsync(int hubId, CancellationToken ct = default);
    Task<IReadOnlyList<Order>> ShipperQueueAsync(int shipperId, CancellationToken ct = default);
    Task<IReadOnlyList<Order>> AdminListAsync(OrderStatus? status, int? hubId, CancellationToken ct = default);
    Task<IReadOnlyList<User>> AvailableShippersAsync(CancellationToken ct = default);
}

// UC1 Place and Manage Orders (owner 524H0055). Coordinates load, price, payment and state;
// every operation runs in one transaction (NFR5) and every status change goes through OrderStateMachine (NFR6).
public sealed class OrderService : IOrderService
{
    private readonly SaigonBiteDbContext _db;
    private readonly IPricingService _pricing;
    private readonly IHubLoadService _load;
    private readonly IPaymentStrategyResolver _payments;
    private readonly IOrderStateMachine _state;
    private readonly ISettingsService _settings;
    private readonly IClock _clock;
    private readonly bool _deferVnPayCancellationRefund;

    public OrderService(SaigonBiteDbContext db, IPricingService pricing, IHubLoadService load, IPaymentStrategyResolver payments,
                        IOrderStateMachine state, ISettingsService settings, IClock clock, IOptions<VnPayOptions>? vnPay = null)
    {
        _db = db;
        _pricing = pricing;
        _load = load;
        _payments = payments;
        _state = state;
        _settings = settings;
        _clock = clock;
        _deferVnPayCancellationRefund = vnPay?.Value is { IsConfigured: true, DeferCancellationRefundForDemo: true };
    }

    // ---------------- Create ----------------

    public async Task<CheckoutPreview> PreviewAsync(CheckoutRequest request, CancellationToken ct = default)
    {
        var customer = await RequireCustomerAsync(request.CustomerId, ct);
        var hub = await _db.Hubs.Include(h => h.HubBrands).SingleOrDefaultAsync(h => h.Id == request.HubId, ct)
                  ?? throw new NotFoundException("Hub not found.");
        if (!hub.IsActive)
            throw new BusinessRuleException("FR24", "This hub is no longer taking orders.", "Bếp này đã ngừng nhận đơn.");

        var distance = await DistanceAsync(hub.Id, request.DeliveryAreaId, ct);
        var area = await _db.DeliveryAreas.SingleAsync(a => a.Id == request.DeliveryAreaId, ct);
        var load = await _load.GetAsync(hub.Id, ct);
        var rain = await _settings.IsHeavyRainAsync(ct);
        var now = _clock.VietnamNow;
        var (items, priceLines) = await LoadLinesAsync(request.Lines, ct);
        var vouchers = await VouchersAsync(request.VoucherCode, ct);

        var quote = _pricing.Quote(new PriceRequest
        {
            Lines = priceLines,
            HubBrandIds = hub.HubBrands.Select(x => x.BrandId).ToList(),
            DistanceKm = distance,
            PlacedAtLocal = now,
            HubLoad = load.Load,
            HeavyRain = rain,
            Vouchers = vouchers
        });

        return new CheckoutPreview
        {
            Hub = hub, Area = area, DistanceKm = distance, Load = load, HeavyRain = rain, PricedAtLocal = now, Quote = quote,
            Lines = request.Lines.Select(l => new PreviewLine(items[l.MenuItemId], l.Quantity, items[l.MenuItemId].Price * l.Quantity)).ToList(),
            CustomerType = customer.CustomerType,
            Methods = _payments.AvailableFor(customer.CustomerType),
            AllMethods = _payments.All,
            CashOnDeliveryAllowed = _payments.IsCashOnDeliveryAllowed(quote.Breakdown.Total)
        };
    }

    public async Task<PlaceOrderResult> PlaceAsync(CheckoutRequest request, PaymentMethod method, Func<Order, PaymentContext> context, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        // Load and price are read again inside the transaction; the preview the customer saw is not trusted.
        var preview = await PreviewAsync(request, ct);
        var customer = await RequireCustomerAsync(request.CustomerId, ct);
        var strategy = _payments.Resolve(method, customer.CustomerType, preview.Quote.Breakdown.Total);   // BR13, BR14

        var voucher = preview.Quote.AppliedVoucherCode is null ? null : await _db.Vouchers.SingleAsync(v => v.Code == preview.Quote.AppliedVoucherCode, ct);
        var order = new Order
        {
            Code = $"TMP-{Guid.NewGuid():N}"[..20],
            CustomerId = customer.Id,
            HubId = preview.Hub.Id,
            DeliveryAreaId = preview.Area.Id,
            DeliveryAddress = string.IsNullOrWhiteSpace(request.AddressNote)
                ? preview.Area.Address
                : $"{request.AddressNote.Trim()} – {preview.Area.Address}",
            DistanceKm = preview.DistanceKm,
            PaymentMethod = method,
            VoucherId = voucher?.Id,
            VoucherCode = voucher?.Code,
            Snapshot = new PriceSnapshot { PlacedAtLocal = preview.PricedAtLocal, HubLoad = preview.Load.Load, HeavyRain = preview.HeavyRain },
            Price = preview.Quote.Breakdown,
            PlacedAtUtc = _clock.UtcNow,
            Lines = preview.Lines.Select(l => new OrderLine
            {
                MenuItemId = l.Item.Id, ItemName = l.Item.Name, BrandCategory = l.Item.Brand.Category,
                UnitPrice = l.Item.Price, Quantity = l.Quantity, LineTotal = l.LineTotal
            }).ToList()
        };
        _state.Start(order, ToActor(customer));
        order.Payment = new Payment
        {
            Method = method, Status = PaymentStatus.Pending, Amount = order.Price.Total, CreatedAtUtc = _clock.UtcNow
        };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);
        order.Code = $"SB-{preview.PricedAtLocal:yy}-{order.Id:00000}";

        var result = await strategy.PayAsync(order, context(order), ct);
        if (result.Status == PaymentStatus.Failed)
        {
            await tx.RollbackAsync(ct);   // E3: no order, line, payment or history row is kept (NFR5)
            throw new BusinessRuleException("NFR5",
                $"The payment could not be started: {result.FailureReason} No order was created and nothing was charged.",
                $"Không khởi tạo được thanh toán: {result.FailureReason} Đơn chưa được tạo và bạn không bị trừ tiền.");
        }
        Apply(order.Payment, result);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new PlaceOrderResult(order.Id, order.Code, result.Status == PaymentStatus.ApprovalRequired ? result.ApprovalUrl : null);
    }

    // The tourist approved on PayPal and came back: capture now (FR36).
    public async Task<Order> CompleteApprovalAsync(int orderId, Actor customer, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync(orderId, ct);
        EnsureCanSee(order, customer);
        var payment = order.Payment!;
        if (payment.Method != PaymentMethod.PayPal)
            throw new BusinessRuleException("FR36", "This is not a PayPal payment.", "Đơn này không thanh toán qua PayPal.");
        if (payment.Status == PaymentStatus.Paid) return order;
        if (payment.Status != PaymentStatus.ApprovalRequired || order.Status != OrderStatus.Placed)
            throw new BusinessRuleException("FR36", "This payment is no longer waiting for approval.", "Thanh toán này không còn chờ duyệt.");

        var strategy = _payments.Get(payment.Method) as IApprovalPaymentStrategy
                       ?? throw new InvalidOperationException($"{payment.Method} does not use buyer approval.");
        var result = await strategy.CaptureAsync(payment, ct);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        if (result.Status == PaymentStatus.Paid)
        {
            Apply(payment, result);
        }
        else
        {
            Apply(payment, result);
            _state.Transition(order, OrderStatus.Cancelled, Actor.System, "PayPal capture failed");
        }
        await SaveAsync(ct);
        await tx.CommitAsync(ct);
        if (result.Status != PaymentStatus.Paid)
            throw new BusinessRuleException("FR36", $"PayPal did not complete the payment: {result.FailureReason}",
                                            $"PayPal chưa hoàn tất thanh toán: {result.FailureReason}");
        return order;
    }

    // The tourist cancelled on the PayPal page: nothing was charged, the order is cancelled by the system.
    public async Task AbandonApprovalAsync(int orderId, Actor customer, string reason, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync(orderId, ct);
        EnsureCanSee(order, customer);
        if (order.Status != OrderStatus.Placed
            || order.Payment is not { Method: PaymentMethod.PayPal, Status: PaymentStatus.ApprovalRequired }) return;
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        order.Payment.Status = PaymentStatus.Failed;
        order.Payment.FailureReason = reason;
        _state.Transition(order, OrderStatus.Cancelled, Actor.System, reason);
        await SaveAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<string> ApplyVnPayNotificationAsync(VnPayNotification notification, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var order = await _db.Orders.Include(o => o.Payment)
            .SingleOrDefaultAsync(o => o.Id == notification.OrderId, ct);
        if (order?.Payment is not { Method: PaymentMethod.VnPay } payment
            || payment.ProviderReference != notification.Reference)
            return "01";
        if (VnPaySandbox.MinorUnits(payment.Amount) != notification.Amount)
            return "04";
        if (payment.Status != PaymentStatus.ApprovalRequired || order.Status != OrderStatus.Placed)
            return "02";

        if (notification.Paid)
        {
            Apply(payment, new PaymentResult(PaymentStatus.Paid, CaptureId: notification.TransactionNo));
        }
        else
        {
            const string reason = "VNPay payment failed or was cancelled";
            Apply(payment, new PaymentResult(PaymentStatus.Failed, FailureReason: reason));
            _state.Transition(order, OrderStatus.Cancelled, Actor.System, reason);
        }

        await SaveAsync(ct);
        await tx.CommitAsync(ct);
        return "00";
    }

    // ---------------- Read ----------------

    public async Task<IReadOnlyList<Order>> ListForCustomerAsync(int customerId, CancellationToken ct = default) =>
        await _db.Orders.AsNoTracking().Include(o => o.Hub).Include(o => o.Payment).Include(o => o.Lines)
            .Where(o => o.CustomerId == customerId).OrderByDescending(o => o.PlacedAtUtc).ToListAsync(ct);

    public async Task<Order> GetAsync(int orderId, Actor actor, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync(orderId, ct);
        EnsureCanSee(order, actor);
        return order;
    }

    // ---------------- Update (only while Placed, BR17) ----------------

    public async Task<CheckoutPreview> PreviewEditAsync(int orderId, Actor customer, IReadOnlyList<CartLineInput> lines, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync(orderId, ct);
        EnsureCanSee(order, customer);
        EnsureEditable(order);
        return await RepriceAsync(order, lines, ct);
    }

    public async Task EditAsync(int orderId, Actor customer, IReadOnlyList<CartLineInput> lines, PaymentMethod? newMethod, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var order = await LoadOrderAsync(orderId, ct);
        EnsureCanSee(order, customer);
        EnsureEditable(order);
        var preview = await RepriceAsync(order, lines, ct);
        var total = preview.Quote.Breakdown.Total;

        // A-08: BR14 is checked again on the new total; a COD order above the limit needs another method first.
        var method = order.PaymentMethod;
        if (method == PaymentMethod.CashOnDelivery && !_payments.IsCashOnDeliveryAllowed(total))
        {
            if (newMethod is null or PaymentMethod.CashOnDelivery)
                throw new BusinessRuleException("BR14",
                    "The new total is above 1,000,000 VND, so Cash on Delivery is no longer possible. Choose another payment method.",
                    "Tổng mới vượt 1.000.000đ nên không thể trả tiền mặt. Hãy chọn phương thức thanh toán khác.");
            if (newMethod == PaymentMethod.PayPal)
                throw new BusinessRuleException("BR14", "PayPal is chosen at checkout only. Pick Apple Pay, or cancel and order again.",
                                                "PayPal chỉ chọn được lúc đặt đơn. Hãy chọn Apple Pay, hoặc hủy và đặt lại.");
            var strategy = _payments.Resolve(newMethod.Value, order.Customer.CustomerType, total);
            if (strategy is VnPayCheckoutStrategy { IsSandboxEnabled: true })
                throw new BusinessRuleException("BR14", "VNPay Sandbox is available at checkout. Cancel and place a new order to use it.",
                                                "VNPay Sandbox chỉ dùng khi đặt đơn. Hãy hủy rồi đặt đơn mới để sử dụng.");
            order.PaymentMethod = newMethod.Value;
            order.Payment!.Method = newMethod.Value;
            order.Payment.Amount = total;
            Apply(order.Payment, await strategy.PayAsync(order, new PaymentContext("", "", ""), ct));
        }
        else if (order.Payment is not null)
        {
            order.Payment.Amount = total;
        }

        _db.OrderLines.RemoveRange(order.Lines);
        order.Lines = preview.Lines.Select(l => new OrderLine
        {
            OrderId = order.Id, MenuItemId = l.Item.Id, ItemName = l.Item.Name, BrandCategory = l.Item.Brand.Category,
            UnitPrice = l.Item.Price, Quantity = l.Quantity, LineTotal = l.LineTotal
        }).ToList();
        order.Price = preview.Quote.Breakdown;
        await SaveAsync(ct);
        await tx.CommitAsync(ct);
    }

    // ---------------- Delete = cancel (BR16) ----------------

    public async Task CancelAsync(int orderId, Actor actor, string? reason, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var order = await LoadOrderAsync(orderId, ct);
        EnsureCanSee(order, actor);
        _state.Transition(order, OrderStatus.Cancelled, actor, reason);
        order.CancelReason = reason;
        if (_deferVnPayCancellationRefund
            && order.Payment is { Method: PaymentMethod.VnPay, Status: PaymentStatus.Paid, ProviderReference: { } reference } payment
            && !reference.StartsWith("VNPAY-SIM-", StringComparison.Ordinal))
        {
            // Sandbox demo only. A refund still needs to be processed separately in the merchant portal.
            payment.Status = PaymentStatus.RefundPending;
        }
        else
        {
            await SettleAfterStopAsync(order, "Order cancelled before payment", ct);   // full refund if paid online (FR23)
        }
        await SaveAsync(ct);
        await tx.CommitAsync(ct);
    }

    // ---------------- Kitchen and delivery (supporting use case F) ----------------

    public async Task MoveAsync(int orderId, OrderStatus to, Actor actor, string? note = null, CancellationToken ct = default)
    {
        if (to == OrderStatus.Cancelled)
        {
            await CancelAsync(orderId, actor, note, ct);
            return;
        }
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var order = await LoadOrderAsync(orderId, ct);
        EnsureCanSee(order, actor);
        _state.Transition(order, to, actor, note);
        if (to == OrderStatus.Failed)
            await SettleAfterStopAsync(order, "Delivery failed – no cash collected", ct);   // A-02
        await SaveAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task ConfirmCashAsync(int orderId, Actor shipper, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync(orderId, ct);
        if (order.ShipperId != shipper.UserId || order.Status != OrderStatus.OutForDelivery)
            throw new BusinessRuleException("BR14", "Only the assigned shipper can confirm cash while the order is out for delivery.",
                                            "Chỉ shipper được phân công mới xác nhận thu tiền khi đơn đang giao.");
        if (order.PaymentMethod != PaymentMethod.CashOnDelivery) return;
        order.CashConfirmed = true;
        order.Payment!.Status = PaymentStatus.Paid;
        order.Payment.PaidAtUtc = _clock.UtcNow;
        order.Payment.ProviderReference = $"COD-{order.Code}";
        await SaveAsync(ct);
    }

    // A-01: the System Admin assigns an available shipper (active and not delivering another order) to a Ready order.
    public async Task AssignShipperAsync(int orderId, int shipperId, Actor admin, CancellationToken ct = default)
    {
        if (admin.Role != UserRole.Admin) throw new ForbiddenException("Only a System Admin can assign shippers.");
        var order = await LoadOrderAsync(orderId, ct);
        if (order.Status != OrderStatus.Ready)
            throw new BusinessRuleException("A-01", "A shipper can be assigned only when the order is Ready.",
                                            "Chỉ phân công shipper khi đơn ở trạng thái Ready.");
        var shipper = await _db.Users.SingleOrDefaultAsync(u => u.Id == shipperId && u.Role == UserRole.Shipper && u.IsActive, ct)
                      ?? throw new BusinessRuleException("A-01", "Choose an active shipper.", "Hãy chọn một shipper đang hoạt động.");
        var busy = await _db.Orders.AnyAsync(o => o.ShipperId == shipperId && o.Status == OrderStatus.OutForDelivery, ct);
        if (busy)
            throw new BusinessRuleException("A-01", $"{shipper.FullName} is delivering another order.", $"{shipper.FullName} đang giao một đơn khác.");
        order.ShipperId = shipperId;
        await SaveAsync(ct);
    }

    public async Task<IReadOnlyList<Order>> KitchenBoardAsync(int hubId, CancellationToken ct = default)
    {
        var since = _clock.UtcNow.AddHours(-12);
        return await _db.Orders.AsNoTracking().Include(o => o.Lines).Include(o => o.Customer).Include(o => o.Payment)
            .Where(o => o.HubId == hubId && o.Payment!.Status != PaymentStatus.ApprovalRequired &&
                        (o.Status == OrderStatus.Placed || o.Status == OrderStatus.Confirmed || o.Status == OrderStatus.Preparing ||
                         o.Status == OrderStatus.Ready || (o.Status == OrderStatus.OutForDelivery && o.PlacedAtUtc > since)))
            .OrderBy(o => o.PlacedAtUtc).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Order>> ShipperQueueAsync(int shipperId, CancellationToken ct = default)
    {
        var since = _clock.UtcNow.AddDays(-1);
        return await _db.Orders.AsNoTracking().Include(o => o.Hub).Include(o => o.Customer).Include(o => o.Payment).Include(o => o.Lines)
            .Where(o => o.ShipperId == shipperId &&
                        (o.Status == OrderStatus.Ready || o.Status == OrderStatus.OutForDelivery || o.PlacedAtUtc > since))
            .OrderBy(o => o.Status).ThenBy(o => o.PlacedAtUtc).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Order>> AdminListAsync(OrderStatus? status, int? hubId, CancellationToken ct = default)
    {
        var q = _db.Orders.AsNoTracking().Include(o => o.Hub).Include(o => o.Customer).Include(o => o.Shipper).Include(o => o.Payment).AsQueryable();
        if (status is not null) q = q.Where(o => o.Status == status);
        if (hubId is not null) q = q.Where(o => o.HubId == hubId);
        return await q.OrderByDescending(o => o.PlacedAtUtc).Take(200).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<User>> AvailableShippersAsync(CancellationToken ct = default)
    {
        var busy = await _db.Orders.Where(o => o.Status == OrderStatus.OutForDelivery && o.ShipperId != null)
                                   .Select(o => o.ShipperId!.Value).Distinct().ToListAsync(ct);
        return await _db.Users.Where(u => u.Role == UserRole.Shipper && u.IsActive && !busy.Contains(u.Id))
                              .OrderBy(u => u.FullName).ToListAsync(ct);
    }

    // ---------------- helpers ----------------

    private async Task<CheckoutPreview> RepriceAsync(Order order, IReadOnlyList<CartLineInput> lines, CancellationToken ct)
    {
        var hub = await _db.Hubs.Include(h => h.HubBrands).SingleAsync(h => h.Id == order.HubId, ct);
        var (items, priceLines) = await LoadLinesAsync(lines, ct);

        // The voucher was valid when the order was placed; it stays applied if the new subtotal still meets its minimum.
        var vouchers = new List<VoucherInfo>();
        if (order.VoucherCode is not null)
        {
            var v = await _db.Vouchers.AsNoTracking().SingleAsync(x => x.Code == order.VoucherCode, ct);
            vouchers.Add(new VoucherInfo(v.Code, v.Type, v.Value, v.MaxDiscount, v.MinSubtotal, v.ValidFrom, v.ValidTo, IsActive: true));
        }

        // BR17: the stored snapshot, never the current time, load or weather.
        var quote = _pricing.Quote(new PriceRequest
        {
            Lines = priceLines,
            HubBrandIds = hub.HubBrands.Select(x => x.BrandId).ToList(),
            DistanceKm = order.DistanceKm,
            PlacedAtLocal = order.Snapshot.PlacedAtLocal,
            HubLoad = order.Snapshot.HubLoad,
            HeavyRain = order.Snapshot.HeavyRain,
            Vouchers = vouchers
        });
        var customerType = order.Customer.CustomerType;
        return new CheckoutPreview
        {
            Hub = hub, Area = order.DeliveryArea!, DistanceKm = order.DistanceKm,
            Load = new HubLoadInfo(hub.Id, 0, hub.Capacity, order.Snapshot.HubLoad),
            HeavyRain = order.Snapshot.HeavyRain, PricedAtLocal = order.Snapshot.PlacedAtLocal, Quote = quote,
            Lines = lines.Select(l => new PreviewLine(items[l.MenuItemId], l.Quantity, items[l.MenuItemId].Price * l.Quantity)).ToList(),
            CustomerType = customerType,
            Methods = _payments.AvailableFor(customerType),
            AllMethods = _payments.All,
            CashOnDeliveryAllowed = _payments.IsCashOnDeliveryAllowed(quote.Breakdown.Total)
        };
    }

    // After a cancel or a failed delivery: refund an online payment in full, void a payment that never happened.
    private async Task SettleAfterStopAsync(Order order, string voidReason, CancellationToken ct)
    {
        var payment = order.Payment;
        if (payment is null) return;
        if (payment.Status == PaymentStatus.Paid)
        {
            var refund = await _payments.Get(payment.Method).RefundAsync(payment, ct);
            payment.Status = refund.Status;
            payment.RefundId = refund.Reference;
            if (refund.Status == PaymentStatus.Refunded)
                payment.RefundedAtUtc = _clock.UtcNow;
        }
        else if (payment.Status is PaymentStatus.Pending or PaymentStatus.ApprovalRequired)
        {
            payment.Status = PaymentStatus.Failed;
            payment.FailureReason = voidReason;
        }
    }

    private void Apply(Payment payment, PaymentResult result)
    {
        payment.Status = result.Status;
        payment.ProviderReference = result.Reference ?? payment.ProviderReference;
        // VNPay's signed URL is used for the immediate redirect and can exceed the stored URL column.
        if (payment.Method != PaymentMethod.VnPay)
            payment.ApprovalUrl = result.ApprovalUrl ?? payment.ApprovalUrl;
        payment.CaptureId = result.CaptureId ?? payment.CaptureId;
        payment.AmountUsd = result.AmountUsd ?? payment.AmountUsd;
        payment.FailureReason = result.FailureReason;
        if (result.Status == PaymentStatus.Paid) payment.PaidAtUtc = _clock.UtcNow;
    }

    private static void EnsureEditable(Order order)
    {
        if (order.Status != OrderStatus.Placed)
            throw new BusinessRuleException("BR17", "Items can be changed only while the order is Placed.",
                                            "Chỉ sửa được món khi đơn còn ở trạng thái Placed.");
        if (order.Payment?.Status == PaymentStatus.Paid && order.PaymentMethod != PaymentMethod.CashOnDelivery)
            throw new BusinessRuleException("BR17", "This order is already paid online. Cancel it for a full refund and place a new order.",
                                            "Đơn đã thanh toán online. Hãy hủy để được hoàn tiền đủ rồi đặt đơn mới.");
        if (order.Payment is { Method: PaymentMethod.VnPay, Status: PaymentStatus.ApprovalRequired })
            throw new BusinessRuleException("BR17", "Wait for the VNPay payment result before editing the order.",
                                            "Chờ kết quả thanh toán VNPay trước khi sửa đơn.");
    }

    // FR35: the owning customer, kitchen staff of the order's hub, the assigned shipper and admins.
    private static void EnsureCanSee(Order order, Actor actor)
    {
        if (actor.IsSystem) return;
        var allowed = actor.Role switch
        {
            UserRole.Customer => order.CustomerId == actor.UserId,
            UserRole.KitchenStaff => order.HubId == actor.HubId,
            UserRole.Shipper => order.ShipperId == actor.UserId,
            UserRole.Admin => true,
            _ => false
        };
        if (!allowed) throw new ForbiddenException("You do not have access to this order.");
    }

    private async Task<Order> LoadOrderAsync(int orderId, CancellationToken ct) =>
        await _db.Orders
            .Include(o => o.Lines).Include(o => o.History.OrderBy(h => h.Id)).Include(o => o.Payment)
            .Include(o => o.Hub).Include(o => o.DeliveryArea).Include(o => o.Customer).Include(o => o.Shipper)
            .AsSplitQuery()
            .SingleOrDefaultAsync(o => o.Id == orderId, ct)
        ?? throw new NotFoundException($"Order {orderId} was not found.");

    private async Task<Customer> RequireCustomerAsync(int customerId, CancellationToken ct) =>
        await _db.Customers.SingleOrDefaultAsync(c => c.Id == customerId && c.IsActive, ct)
        ?? throw new ForbiddenException("Only an active customer account can order.");

    private async Task<decimal> DistanceAsync(int hubId, int areaId, CancellationToken ct)
    {
        var d = await _db.HubDistances.Where(x => x.HubId == hubId && x.DeliveryAreaId == areaId)
                                      .Select(x => (decimal?)x.DistanceKm).SingleOrDefaultAsync(ct);
        return d ?? throw new BusinessRuleException("BR2", "This hub does not deliver to the chosen address.",
                                                    "Bếp này không giao tới địa chỉ đã chọn.");
    }

    private async Task<(Dictionary<int, MenuItem> Items, List<PriceLine> Lines)> LoadLinesAsync(IReadOnlyList<CartLineInput> lines, CancellationToken ct)
    {
        var ids = lines.Select(l => l.MenuItemId).Distinct().ToList();
        var items = await _db.MenuItems.Include(i => i.Brand).Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        if (items.Count != ids.Count)
            throw new BusinessRuleException("BR12", "One of the items no longer exists.", "Có món không còn trong thực đơn.");
        var priceLines = lines.Select(l =>
        {
            var i = items[l.MenuItemId];
            return new PriceLine(i.Id, i.Name, i.Price, l.Quantity, i.IsAvailable && i.IsActive && i.Brand.IsActive, i.BrandId);
        }).ToList();
        return (items, priceLines);
    }

    private async Task<List<VoucherInfo>> VouchersAsync(string? codes, CancellationToken ct)
    {
        var list = new List<VoucherInfo>();
        if (string.IsNullOrWhiteSpace(codes)) return list;
        foreach (var code in codes.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var c = code.Trim().ToUpperInvariant();
            var v = await _db.Vouchers.AsNoTracking().SingleOrDefaultAsync(x => x.Code == c, ct);
            list.Add(v is null
                ? new VoucherInfo(c, VoucherType.Fixed, 0, null, 0, DateOnly.MinValue, DateOnly.MinValue, IsActive: false)
                : new VoucherInfo(v.Code, v.Type, v.Value, v.MaxDiscount, v.MinSubtotal, v.ValidFrom, v.ValidTo, v.IsActive));
        }
        return list;
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Two people moved the same order at once; RowVersion lets only the first one win (NFR5).
            throw new BusinessRuleException("NFR5", "Someone else changed this order a moment ago. Reload and try again.",
                                            "Đơn vừa được người khác cập nhật. Hãy tải lại trang và thử lại.");
        }
    }

    private static Actor ToActor(Customer c) => new(c.Id, UserRole.Customer, c.FullName, null, c.CustomerType);
}
