using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Business;
using SaigonBite.Data;

namespace SaigonBite.Web.Controllers;

public sealed record OrdersPage(OrderRole Role, IReadOnlyList<Order> Orders, bool English);
public sealed record DetailsPage(Order Order, OrderDetails Details, OrderRole Role, IReadOnlyList<AppUser> Shippers, bool English);
public sealed record CheckoutPage(Guid Id, bool Editing, CheckoutForm Form, IReadOnlyList<HubOption> Hubs,
    IReadOnlyList<CatalogItem> Items, IReadOnlyList<PaymentMethod> Methods, PriceBreakdown? Quote, bool English);
public sealed record PricePage(PriceBreakdown Price, bool English);
public sealed record RevenuePage(DateOnly From, DateOnly To, Revenue Revenue);

public sealed class CheckoutForm
{
    public Guid Id { get; set; }
    public int ZoneId { get; set; } = 1;
    public int HubId { get; set; }
    public string Address { get; set; } = "";
    public string? VoucherCode { get; set; }
    public PaymentMethod Method { get; set; }
    public Dictionary<int, int> Quantities { get; set; } = [];

    public CheckoutRequest Request() => new(HubId, Address, ZoneId, VoucherCode, Method,
        Quantities.Where(line => line.Value != 0).Select(line => new LineRequest(line.Key, line.Value)).ToArray());
}

[Authorize, Route("orders")]
public sealed class OrdersController(OrderService orders, SaigonBiteDbContext db,
    UserManager<AppUser> users, IConfiguration configuration, TimeProvider clock) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var user = await ActiveUserAsync();
        if (user is null) return Forbid();
        var list = await orders.VisibleOrders(OrderService.Actor(user)).OrderByDescending(order => order.PlacedUtc)
            .ToListAsync(ct);
        return View(new OrdersPage(user.OrderRole, list, IsTourist(user)));
    }

    [HttpGet("checkout")]
    public async Task<IActionResult> Checkout(int zoneId = 1, int hubId = 0, CancellationToken ct = default)
    {
        var user = await ActiveUserAsync();
        if (user?.OrderRole != OrderRole.Customer) return Forbid();
        return View(await CheckoutPageAsync(user, new CheckoutForm { Id = Guid.NewGuid(), ZoneId = zoneId, HubId = hubId }, false, null, ct));
    }

    [HttpGet("{id:guid}/edit")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var user = await ActiveUserAsync();
        if (user?.OrderRole != OrderRole.Customer) return Forbid();
        var order = await orders.GetAsync(id, OrderService.Actor(user), ct);
        if (order.Status != OrderStatus.Placed) return Conflict();
        OrderDetails details = order.ReadDetails();
        var form = new CheckoutForm
        {
            Id = id,
            HubId = order.HubId,
            Address = order.Address,
            Method = details.Payment.Method,
            VoucherCode = details.VoucherCode,
            Quantities = details.Lines.ToDictionary(line => line.ItemId, line => line.Quantity)
        };
        return View("Checkout", await CheckoutPageAsync(user, form, true, details.Price, ct));
    }

    [HttpPost("checkout"), HttpPost("{id:guid}/edit")]
    public async Task<IActionResult> Submit([FromRoute] Guid? id, CheckoutForm form, string command, CancellationToken ct)
    {
        var user = await ActiveUserAsync();
        if (user?.OrderRole != OrderRole.Customer) return Forbid();
        bool editing = id.HasValue;
        if (id.HasValue) form.Id = id.Value;
        if (form.Id == Guid.Empty) form.Id = Guid.NewGuid();
        Order? existing = editing ? await orders.GetAsync(form.Id, OrderService.Actor(user), ct) : null;
        if (existing is not null) form.HubId = existing.HubId;
        PriceBreakdown? quote = null;
        try
        {
            if (ModelState.IsValid && command == "quote")
            {
                var result = await orders.QuoteAsync(user, form.Request(), existing?.ReadDetails(), ct);
                quote = result.Details.Price;
            }
            else if (ModelState.IsValid && command == "save")
            {
                Uri returnUrl = Callback(form.Id, "paypal");
                Uri cancelUrl = Callback(form.Id, "details");
                Order order = editing
                    ? await orders.EditAsync(form.Id, user, form.Request(), returnUrl, cancelUrl, ct)
                    : await orders.PlaceAsync(form.Id, user, form.Request(), returnUrl, cancelUrl, ct);
                Uri? approval = order.ReadDetails().Payment.ApprovalUrl;
                return approval is null ? RedirectToAction(nameof(Details), new { id = order.Id }) : Redirect(approval.AbsoluteUri);
            }
        }
        catch (OrderRuleException error)
        {
            ModelState.AddModelError("", error.Message);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError("", "PayPal chưa phản hồi. Vui lòng thử lại.");
        }
        return View("Checkout", await CheckoutPageAsync(user, form, editing, quote, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var user = await ActiveUserAsync();
        if (user is null) return Forbid();
        var order = await orders.GetAsync(id, OrderService.Actor(user), ct);
        List<AppUser> shippers = user.OrderRole == OrderRole.Admin && order.Status == OrderStatus.Ready
            ? await db.Users.Where(shipper => shipper.Active && shipper.OrderRole == OrderRole.Shipper
                && !db.Orders.Any(active => active.ShipperId == shipper.Id && active.Status == OrderStatus.OutForDelivery)).ToListAsync(ct)
            : [];
        return View(new DetailsPage(order, order.ReadDetails(), user.OrderRole, shippers, IsTourist(user)));
    }

    [HttpGet("{id:guid}/paypal")]
    public async Task<IActionResult> PayPal(Guid id, string token, CancellationToken ct)
    {
        var user = await ActiveUserAsync();
        if (user?.OrderRole != OrderRole.Customer) return Forbid();
        await orders.CaptureAsync(id, user, token, ct);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:guid}/status")]
    public async Task<IActionResult> Transition(Guid id, OrderStatus next, bool cashCollected, string? reason, CancellationToken ct)
    {
        var user = await ActiveUserAsync();
        if (user is null) return Forbid();
        if (!ModelState.IsValid) return BadRequest();
        await orders.TransitionAsync(id, OrderService.Actor(user), next, cashCollected, reason, ct);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:guid}/shipper")]
    public async Task<IActionResult> Assign(Guid id, string shipperId, CancellationToken ct)
    {
        var user = await ActiveUserAsync();
        if (user?.OrderRole != OrderRole.Admin) return Forbid();
        await orders.AssignAsync(id, OrderService.Actor(user), shipperId, ct);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("revenue")]
    public async Task<IActionResult> Revenue(DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var user = await ActiveUserAsync();
        if (user?.OrderRole != OrderRole.Admin) return Forbid();
        if (!ModelState.IsValid) return BadRequest();
        DateOnly today = DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime);
        DateOnly start = from ?? new DateOnly(today.Year, today.Month, 1);
        DateOnly end = to ?? today;
        return View(new RevenuePage(start, end, await orders.RevenueAsync(start, end, ct)));
    }

    private static bool IsTourist(AppUser user) => user.OrderRole == OrderRole.Customer && user.CustomerType == CustomerType.Tourist;

    private async Task<AppUser?> ActiveUserAsync()
        => await users.GetUserAsync(User) is { Active: true } user ? user : null;

    private Uri Callback(Guid id, string route)
    {
        string path = route == "paypal" ? $"/orders/{id}/paypal" : $"/orders/{id}";
        if (Uri.TryCreate(configuration["PayPal:PublicBaseUrl"], UriKind.Absolute, out Uri? baseUrl))
            return new Uri(baseUrl, path);
        return new Uri($"{Request.Scheme}://{Request.Host}{path}");
    }

    private async Task<CheckoutPage> CheckoutPageAsync(AppUser user, CheckoutForm form, bool editing, PriceBreakdown? quote, CancellationToken ct)
    {
        if (!OrderService.Zones.Any(zone => zone.Id == form.ZoneId)) form.ZoneId = 1;
        var hubs = await orders.HubsAsync(form.ZoneId, ct);
        if (form.HubId == 0) form.HubId = hubs.FirstOrDefault(hub => hub.Load < 0.9m && hub.DistanceKm <= 8)?.Hub.Id ?? 0;
        var menu = await db.Catalog.Where(item => item.HubId == form.HubId && item.Available).OrderBy(item => item.Id).ToListAsync(ct);
        PaymentMethod[] methods = user.CustomerType == CustomerType.Local
            ? [PaymentMethod.Cod, PaymentMethod.MoMo, PaymentMethod.VnPay]
            : [PaymentMethod.Cod, PaymentMethod.ApplePay, PaymentMethod.PayPal];
        return new CheckoutPage(form.Id, editing, form, hubs, menu, methods, quote, IsTourist(user));
    }
}
