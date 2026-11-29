using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaigonBite.Business.Catalog;
using SaigonBite.Business.Common;
using SaigonBite.Business.Hubs;
using SaigonBite.Business.Orders;
using SaigonBite.Business.Payments;
using SaigonBite.Business.Payments.VnPay;
using SaigonBite.Business.Pricing;
using SaigonBite.Business.Reports;
using SaigonBite.Data.Entities;
using SaigonBite.Tests.Payments;
using SaigonBite.Tests.Support;

namespace SaigonBite.Tests.Orders;

// UC1 Place and Manage Orders (owner 524H0055) through OrderService on a real (SQLite) database:
// one transaction per operation (NFR5), snapshot re-pricing (BR17), refunds (BR16), access control (FR35).
public class OrderServiceTests
{
    private static readonly DateTime Afternoon = new(2026, 11, 30, 15, 0, 0);

    private sealed class FailingStrategy : IPaymentStrategy
    {
        public PaymentMethod Method => PaymentMethod.MoMo;
        public CustomerType? Group => CustomerType.Local;
        public Task<PaymentResult> PayAsync(Order o, PaymentContext c, CancellationToken ct = default) =>
            Task.FromResult(new PaymentResult(PaymentStatus.Failed, FailureReason: "Wallet declined."));
        public Task<PaymentResult> RefundAsync(Payment p, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static (OrderService Svc, TestDb Db, FixedClock Clock) Create(
        IEnumerable<IPaymentStrategy>? strategies = null, DateTime? at = null, IOptions<VnPayOptions>? vnPay = null)
    {
        var clock = new FixedClock(at ?? Afternoon);
        var t = new TestDb(clock);
        var svc = new OrderService(t.Db, new PricingService(), new HubLoadService(t.Db),
            new PaymentStrategyResolver(strategies ?? PaymentStrategyTests.Registered()),
            new OrderStateMachine(clock), new SettingsService(t.Db, clock), clock, vnPay);
        return (svc, t, clock);
    }

    private static CheckoutRequest LocalExample(TestDb t) => new()
    {
        CustomerId = t.Local.Id,
        HubId = t.Hub("TD").Id,
        DeliveryAreaId = t.Area("Landmark 81").Id,
        Lines = new[]
        {
            new CartLineInput(t.Item("Phở bò tái").Id, 2),
            new CartLineInput(t.Item("Gỏi cuốn tôm thịt").Id, 1),
            new CartLineInput(t.Item("Bánh mì thịt nướng").Id, 1)
        }
    };

    private static PaymentContext Ctx(Order o) => new("http://test/return", "http://test/cancel", $"/checkout/paypal/simulate?orderId={o.Id}");

    [Fact(DisplayName = "T-53 / UC1 Create: the specification example is placed at 205,000 with snapshot, payment and history")]
    public async Task PlaceLocalExample()
    {
        var (svc, t, _) = Create();
        using var _t = t;
        t.FillHub("TD", 4);   // 20% load
        var result = await svc.PlaceAsync(LocalExample(t), PaymentMethod.CashOnDelivery, Ctx);

        var order = await t.Db.Orders.Include(o => o.Lines).Include(o => o.History).Include(o => o.Payment).SingleAsync(o => o.Id == result.OrderId);
        Assert.Equal(205_000m, order.Price.Total);
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(3, order.Lines.Count);
        Assert.Equal((Afternoon, 0.20m, false), (order.Snapshot.PlacedAtLocal, order.Snapshot.HubLoad, order.Snapshot.HeavyRain));
        Assert.Equal(PaymentStatus.Pending, order.Payment!.Status);
        Assert.Single(order.History);
        Assert.Equal($"SB-26-{order.Id:00000}", result.Code);
        Assert.Null(result.RedirectUrl);
    }

    [Theory(DisplayName = "R1-01 FR25: whole-dong category allocations add up to the order total")]
    [InlineData(1, 419_000, 117_140, 31_538, 270_322)]
    [InlineData(3, 482_000, 117_122, 94_598, 270_280)]
    public async Task RevenueCategoryTotalsMatch(int rolls, int total, int noodles, int streetFood, int bowls)
    {
        var (svc, t, _) = Create();
        using var db = t;
        var hub = t.Hub("TD");
        var request = new CheckoutRequest
        {
            CustomerId = t.Local.Id,
            HubId = hub.Id,
            DeliveryAreaId = t.Area("Landmark 81").Id,
            Lines = new[]
            {
                new CartLineInput(t.Item("Phở bò tái").Id, 2),
                new CartLineInput(t.Item("Gỏi cuốn tôm thịt").Id, rolls),
                new CartLineInput(t.Item("Poke cá hồi").Id, 3)
            }
        };
        await svc.PlaceAsync(request, PaymentMethod.CashOnDelivery, Ctx);

        var day = DateOnly.FromDateTime(Afternoon);
        var report = await new RevenueReportService(t.Db).BuildAsync(new ReportFilter(day, day, hub.Id));

        Assert.Equal(total, report.Revenue);
        Assert.Equal(report.Revenue, report.ByCategory.Sum(c => c.Revenue));
        Assert.Equal(report.Revenue, Assert.Single(report.ByMethod).Revenue);
        var categories = report.ByCategory.ToDictionary(c => c.Category, c => c.Revenue);
        Assert.Equal(noodles, categories["Noodles & soups"]);
        Assert.Equal(streetFood, categories["Street food"]);
        Assert.Equal(bowls, categories["Healthy bowls"]);
    }

    [Fact(DisplayName = "OS-01 BR8 / A1: a full hub (92%) refuses the order and nothing is stored")]
    public async Task FullHubRefuses()
    {
        var (svc, t, _) = Create();
        using var _t = t;
        t.FillHub("D1", 23);
        var req = LocalExample(t);
        req = new CheckoutRequest { CustomerId = req.CustomerId, HubId = t.Hub("D1").Id, DeliveryAreaId = req.DeliveryAreaId, Lines = req.Lines };
        var before = await t.Db.Orders.CountAsync();
        Assert.Equal("BR8", (await Assert.ThrowsAsync<BusinessRuleException>(() => svc.PlaceAsync(req, PaymentMethod.CashOnDelivery, Ctx))).RuleId);
        Assert.Equal(before, await t.Db.Orders.CountAsync());
    }

    [Fact(DisplayName = "OS-02 E3 / NFR5: a failed payment rolls back; no order, line, payment or history row remains")]
    public async Task FailedPaymentRollsBack()
    {
        var strategies = PaymentStrategyTests.Registered().Where(s => s.Method != PaymentMethod.MoMo).Append(new FailingStrategy());
        var (svc, t, _) = Create(strategies);
        using var _t = t;
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => svc.PlaceAsync(LocalExample(t), PaymentMethod.MoMo, Ctx));
        Assert.Equal("NFR5", ex.RuleId);
        Assert.Equal(0, await t.Db.Orders.CountAsync());
        Assert.Equal(0, await t.Db.OrderStatusHistory.CountAsync());
        Assert.Equal(0, await t.Db.Payments.CountAsync());
    }

    [Fact(DisplayName = "T-59 / BR13: a Local Customer cannot place an order paid with Apple Pay")]
    public async Task WrongGroupMethod()
    {
        var (svc, t, _) = Create();
        using var _t = t;
        Assert.Equal("BR13", (await Assert.ThrowsAsync<BusinessRuleException>(() => svc.PlaceAsync(LocalExample(t), PaymentMethod.ApplePay, Ctx))).RuleId);
    }

    [Fact(DisplayName = "OS-03 FR36: a tourist PayPal order waits for approval, then capture marks it Paid")]
    public async Task PayPalApproveAndCapture()
    {
        var (svc, t, _) = Create();
        using var _t = t;
        var tourist = t.Tourist;
        var req = new CheckoutRequest
        {
            CustomerId = tourist.Id, HubId = t.Hub("TD").Id, DeliveryAreaId = t.Area("Saigon Riverside").Id,
            Lines = new[] { new CartLineInput(t.Item("Poke cá hồi").Id, 2), new CartLineInput(t.Item("Salad gà nướng").Id, 1), new CartLineInput(t.Item("Nước cam tươi").Id, 1) }
        };
        var placed = await svc.PlaceAsync(req, PaymentMethod.PayPal, Ctx);
        Assert.StartsWith("/checkout/paypal/simulate", placed.RedirectUrl);
        var actor = new Actor(tourist.Id, UserRole.Customer, tourist.FullName, null, CustomerType.Tourist);
        var order = await svc.CompleteApprovalAsync(placed.OrderId, actor);
        Assert.Equal(PaymentStatus.Paid, order.Payment!.Status);
        Assert.NotNull(order.Payment.CaptureId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task VnPayNotificationSettlesExactlyOnce(bool succeeded)
    {
        using var http = new HttpClient();
        var sandbox = new VnPaySandbox(Options.Create(new VnPayOptions
        {
            TmnCode = Guid.NewGuid().ToString("N")[..8],
            HashSecret = Guid.NewGuid().ToString("N"),
            ReturnUrl = "https://example.com/checkout/vnpay/return",
            RefundIpAddress = "192.0.2.1"
        }), http, new FixedClock(Afternoon));
        var strategies = PaymentStrategyTests.Registered().Where(s => s.Method != PaymentMethod.VnPay)
            .Append(new VnPayCheckoutStrategy(sandbox));
        var (svc, t, _) = Create(strategies);
        using var database = t;
        var placed = await svc.PlaceAsync(LocalExample(t), PaymentMethod.VnPay,
            order => Ctx(order) with { ClientIp = "192.0.2.2" });
        var actor = new Actor(t.Local.Id, UserRole.Customer, t.Local.FullName, null, CustomerType.Local);
        var order = await svc.GetAsync(placed.OrderId, actor);
        var payment = order.Payment!;
        var notification = new VnPayNotification(order.Id, payment.ProviderReference!,
            VnPaySandbox.MinorUnits(payment.Amount), succeeded, "12345678");

        Assert.StartsWith("https://sandbox.vnpaytest.vn/", placed.RedirectUrl);
        Assert.Equal(PaymentStatus.ApprovalRequired, payment.Status);
        Assert.Null(payment.ApprovalUrl);
        Assert.Equal("04", await svc.ApplyVnPayNotificationAsync(notification with { Amount = notification.Amount + 1 }));
        Assert.Equal("01", await svc.ApplyVnPayNotificationAsync(notification with { Reference = "other" }));
        await svc.AbandonApprovalAsync(order.Id, actor, "PayPal cancellation cannot affect VNPay");
        Assert.Equal(PaymentStatus.ApprovalRequired, payment.Status);
        await Assert.ThrowsAsync<InvalidTransitionException>(() => svc.CancelAsync(order.Id, actor, null));
        t.Db.ChangeTracker.Clear();

        Assert.Equal("00", await svc.ApplyVnPayNotificationAsync(notification));
        Assert.Equal("02", await svc.ApplyVnPayNotificationAsync(notification));
        t.Db.ChangeTracker.Clear();
        order = await svc.GetAsync(placed.OrderId, actor);
        Assert.Equal(succeeded ? PaymentStatus.Paid : PaymentStatus.Failed, order.Payment!.Status);
        Assert.Equal(succeeded ? "12345678" : null, order.Payment.CaptureId);
        Assert.Equal(succeeded ? OrderStatus.Placed : OrderStatus.Cancelled, order.Status);
        Assert.Equal(succeeded ? 1 : 2, order.History.Count);
    }

    [Fact(DisplayName = "T-56 / FR35: a customer cannot open another customer's order")]
    public async Task T56()
    {
        var (svc, t, _) = Create();
        using var _t = t;
        var placed = await svc.PlaceAsync(LocalExample(t), PaymentMethod.CashOnDelivery, Ctx);
        var stranger = new Actor(t.Tourist.Id, UserRole.Customer, "Emma", null, CustomerType.Tourist);
        await Assert.ThrowsAsync<ForbiddenException>(() => svc.GetAsync(placed.OrderId, stranger));
    }

    [Fact(DisplayName = "T-52 / BR17: an edit re-prices with the placement snapshot, not the current rain flag or load")]
    public async Task EditUsesSnapshot()
    {
        var (svc, t, clock) = Create();
        using var _t = t;
        t.FillHub("TD", 4);
        var placed = await svc.PlaceAsync(LocalExample(t), PaymentMethod.CashOnDelivery, Ctx);
        var me = new Actor(t.Local.Id, UserRole.Customer, "Trần Minh Anh", null, CustomerType.Local);

        await new SettingsService(t.Db, clock).SetHeavyRainAsync(true, Actor.System);  // rain now
        t.FillHub("TD", 10);                                                           // and the kitchen is busier
        clock.VietnamNow = new DateTime(2026, 11, 30, 18, 0, 0);                       // and it is rush hour

        var lines = new[] { new CartLineInput(t.Item("Phở bò tái").Id, 3), new CartLineInput(t.Item("Gỏi cuốn tôm thịt").Id, 1) };
        await svc.EditAsync(placed.OrderId, me, lines, null);
        var order = await t.Db.Orders.AsNoTracking().SingleAsync(o => o.Id == placed.OrderId);
        // S = 230,000; Q = 23,000 (snapshot 20%); D = 25,000; no rush, no rain -> 232,000
        Assert.Equal((230_000m, 23_000m, 0m, 0m, 232_000m),
                     (order.Price.Subtotal, order.Price.QuietKitchenDiscount, order.Price.RushHourSurcharge, order.Price.RainSurcharge, order.Price.Total));
    }

    [Fact(DisplayName = "OS-04 A-08 / BR14: an edit that pushes a COD order above 1,000,000 needs another method")]
    public async Task EditAboveCodLimit()
    {
        var (svc, t, _) = Create();
        using var _t = t;
        var placed = await svc.PlaceAsync(LocalExample(t), PaymentMethod.CashOnDelivery, Ctx);
        var me = new Actor(t.Local.Id, UserRole.Customer, "Trần Minh Anh", null, CustomerType.Local);
        var big = new[] { new CartLineInput(t.Item("Phở bò tái").Id, 20) };   // 1,300,000 of items
        Assert.Equal("BR14", (await Assert.ThrowsAsync<BusinessRuleException>(() => svc.EditAsync(placed.OrderId, me, big, null))).RuleId);
        await svc.EditAsync(placed.OrderId, me, big, PaymentMethod.MoMo);
        var order = await t.Db.Orders.Include(o => o.Payment).AsNoTracking().SingleAsync(o => o.Id == placed.OrderId);
        Assert.Equal((PaymentMethod.MoMo, PaymentStatus.Paid), (order.PaymentMethod, order.Payment!.Status));
    }

    [Fact(DisplayName = "OS-05 BR16 / FR23: cancelling an online-paid order refunds it in full")]
    public async Task CancelRefunds()
    {
        var (svc, t, _) = Create();
        using var _t = t;
        var placed = await svc.PlaceAsync(LocalExample(t), PaymentMethod.MoMo, Ctx);
        var me = new Actor(t.Local.Id, UserRole.Customer, "Trần Minh Anh", null, CustomerType.Local);
        await svc.CancelAsync(placed.OrderId, me, "Changed my mind");
        var order = await t.Db.Orders.Include(o => o.Payment).Include(o => o.History).AsNoTracking().SingleAsync(o => o.Id == placed.OrderId);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(PaymentStatus.Refunded, order.Payment!.Status);
        Assert.Equal(2, order.History.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CancelSandboxOrderWithUnavailableRefund(bool demoEnabled)
    {
        var options = Options.Create(new VnPayOptions
        {
            TmnCode = Guid.NewGuid().ToString("N")[..8],
            HashSecret = Guid.NewGuid().ToString("N"),
            ReturnUrl = "https://example.com/checkout/vnpay/return",
            RefundIpAddress = "192.0.2.1",
            DeferCancellationRefundForDemo = demoEnabled
        });
        using var gateway = new UnavailableRefundGateway();
        using var http = new HttpClient(gateway, disposeHandler: false);
        var sandbox = new VnPaySandbox(options, http, new FixedClock(Afternoon));
        var strategies = PaymentStrategyTests.Registered().Where(strategy => strategy.Method != PaymentMethod.VnPay)
            .Append(new VnPayCheckoutStrategy(sandbox));
        var (svc, t, _) = Create(strategies, vnPay: options);
        using var database = t;
        var actor = new Actor(t.Local.Id, UserRole.Customer, t.Local.FullName, null, CustomerType.Local);
        var placed = await svc.PlaceAsync(LocalExample(t), PaymentMethod.VnPay,
            order => Ctx(order) with { ClientIp = "192.0.2.2" });
        var payment = (await svc.GetAsync(placed.OrderId, actor)).Payment!;
        var notification = new VnPayNotification(placed.OrderId, payment.ProviderReference!,
            VnPaySandbox.MinorUnits(payment.Amount), true, "12345678");
        Assert.Equal("00", await svc.ApplyVnPayNotificationAsync(notification));

        if (demoEnabled)
            await svc.CancelAsync(placed.OrderId, actor, "Demo cancellation");
        else
            Assert.Equal("FR23", (await Assert.ThrowsAsync<BusinessRuleException>(
                () => svc.CancelAsync(placed.OrderId, actor, "Demo cancellation"))).RuleId);

        t.Db.ChangeTracker.Clear();
        var updated = await svc.GetAsync(placed.OrderId, actor);
        Assert.Equal(demoEnabled ? OrderStatus.Cancelled : OrderStatus.Placed, updated.Status);
        Assert.Equal(demoEnabled ? PaymentStatus.RefundPending : PaymentStatus.Paid, updated.Payment!.Status);
        Assert.Equal(demoEnabled ? 0 : 1, gateway.Requests);
        Assert.Null(updated.Payment.RefundId);
        Assert.Null(updated.Payment.RefundedAtUtc);
        Assert.Equal(demoEnabled ? 2 : 1, updated.History.Count);
    }

    private sealed class UnavailableRefundGateway : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.Forbidden));
        }
    }

    [Fact(DisplayName = "OS-06 BR16: a Preparing order can no longer be cancelled by the customer")]
    public async Task CancelTooLate()
    {
        var (svc, t, _) = Create();
        using var _t = t;
        var placed = await svc.PlaceAsync(LocalExample(t), PaymentMethod.CashOnDelivery, Ctx);
        var kitchen = t.Staff("kitchen.td@saigonbite.vn");
        var k = new Actor(kitchen.Id, UserRole.KitchenStaff, kitchen.FullName, kitchen.HubId);
        await svc.MoveAsync(placed.OrderId, OrderStatus.Confirmed, k);
        await svc.MoveAsync(placed.OrderId, OrderStatus.Preparing, k);
        var me = new Actor(t.Local.Id, UserRole.Customer, "Trần Minh Anh", null, CustomerType.Local);
        Assert.Equal("BR15", (await Assert.ThrowsAsync<InvalidTransitionException>(() => svc.CancelAsync(placed.OrderId, me, null))).RuleId);
    }

    [Fact(DisplayName = "OS-07 Supporting use case F: full delivery of a COD order, cash confirmed, payment Paid, 6 history rows")]
    public async Task FullDelivery()
    {
        var (svc, t, _) = Create();
        using var _t = t;
        var placed = await svc.PlaceAsync(LocalExample(t), PaymentMethod.CashOnDelivery, Ctx);
        var kitchen = t.Staff("kitchen.td@saigonbite.vn");
        var k = new Actor(kitchen.Id, UserRole.KitchenStaff, kitchen.FullName, kitchen.HubId);
        var shipperUser = t.Staff("shipper.an@saigonbite.vn");
        var s = new Actor(shipperUser.Id, UserRole.Shipper, shipperUser.FullName);
        await svc.MoveAsync(placed.OrderId, OrderStatus.Confirmed, k);
        await svc.MoveAsync(placed.OrderId, OrderStatus.Preparing, k);
        await svc.MoveAsync(placed.OrderId, OrderStatus.Ready, k);
        await svc.AssignShipperAsync(placed.OrderId, shipperUser.Id, new Actor(1, UserRole.Admin, "Admin"));
        await svc.MoveAsync(placed.OrderId, OrderStatus.OutForDelivery, s);
        await Assert.ThrowsAsync<InvalidTransitionException>(() => svc.MoveAsync(placed.OrderId, OrderStatus.Delivered, s));
        await svc.ConfirmCashAsync(placed.OrderId, s);
        await svc.MoveAsync(placed.OrderId, OrderStatus.Delivered, s);
        var order = await t.Db.Orders.Include(o => o.Payment).Include(o => o.History).AsNoTracking().SingleAsync(o => o.Id == placed.OrderId);
        Assert.Equal((OrderStatus.Delivered, PaymentStatus.Paid, 6), (order.Status, order.Payment!.Status, order.History.Count));
    }
}
