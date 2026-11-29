using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Business.Pricing;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Setup;

// 30 days of order history so that R1, R2 and the dashboard have data in a demo.
// Every order is priced by PricingService and has a complete status history, so the reports read real rows.
// The orders that are still running give Hub D1 a load of 92% (full) and Hub TD 20% (quiet), as in the prototype.
public static class OrderHistorySeeder
{
    public static async Task SeedAsync(SaigonBiteDbContext db, IClock clock, int days = 30, CancellationToken ct = default)
    {
        if (await db.Orders.AnyAsync(ct)) return;
        var rnd = new Random(2026);
        var pricing = new PricingService();
        var nowLocal = clock.VietnamNow;

        var hubs = await db.Hubs.Include(h => h.HubBrands).Include(h => h.Distances).ThenInclude(d => d.DeliveryArea).ToListAsync(ct);
        var items = await db.MenuItems.Include(i => i.Brand).Where(i => i.IsAvailable).ToListAsync(ct);
        var locals = await db.LocalCustomers.ToListAsync(ct);
        var tourists = await db.ForeignTourists.ToListAsync(ct);
        var kitchen = await db.Users.Where(u => u.Role == UserRole.KitchenStaff).ToListAsync(ct);
        var shippers = await db.Users.Where(u => u.Role == UserRole.Shipper).OrderBy(u => u.Id).ToListAsync(ct);
        var vouchers = await db.Vouchers.Where(v => v.IsActive).ToListAsync(ct);

        var profile = new Dictionary<string, (int PerDay, double LoadMin, double LoadMax, double PrepMean)>
        {
            ["D1"] = (13, 0.55, 0.89, 18.6),
            ["BT"] = (10, 0.30, 0.70, 15.2),
            ["TD"] = (8, 0.08, 0.38, 12.4),
            ["Q7"] = (6, 0.35, 0.75, 14.1),
            ["GV"] = (5, 0.30, 0.60, 16.0),
        };

        var orders = new List<Order>();
        for (var dayOffset = -days; dayOffset <= 0; dayOffset++)
        {
            var day = nowLocal.Date.AddDays(dayOffset);
            var rainyEvening = rnd.NextDouble() < 0.2;
            foreach (var hub in hubs)
            {
                if (!hub.IsActive && hub.DeactivatedAtUtc is { } off && VietnamClock.ToUtc(day) >= off) continue;
                var p = profile[hub.Code];
                var count = Math.Max(1, p.PerDay + rnd.Next(-3, 4));
                for (var i = 0; i < count; i++)
                {
                    var placed = day.Add(RandomTime(rnd));
                    if (placed > nowLocal.AddMinutes(-90)) continue; // recent orders are created below as running orders
                    var order = Build(db, pricing, rnd, hub, items, locals, tourists, vouchers, placed, rainyEvening,
                                      (decimal)(p.LoadMin + rnd.NextDouble() * (p.LoadMax - p.LoadMin)));
                    if (order is null) continue;
                    var outcome = rnd.NextDouble();
                    var k = kitchen.FirstOrDefault(s => s.HubId == hub.Id);
                    var shipper = shippers[rnd.Next(shippers.Count)];
                    if (outcome < 0.07) Cancel(order, rnd, k);
                    else if (outcome < 0.10) Deliver(order, rnd, k, shipper, p.PrepMean, fail: true);
                    else Deliver(order, rnd, k, shipper, p.PrepMean, fail: false);
                    orders.Add(order);
                }
            }
        }

        // Running orders: Confirmed + Preparing give the current load of each hub.
        var running = new Dictionary<string, int> { ["D1"] = 23, ["BT"] = 9, ["TD"] = 4, ["Q7"] = 10 };
        foreach (var hub in hubs.Where(h => h.IsActive))
        {
            var k = kitchen.FirstOrDefault(s => s.HubId == hub.Id);
            for (var i = 0; i < running.GetValueOrDefault(hub.Code); i++)
            {
                var placed = nowLocal.AddMinutes(-rnd.Next(6, 40));
                var order = Build(db, pricing, rnd, hub, items, locals, tourists, vouchers, placed, false, 0.5m);
                if (order is null) { i--; continue; }
                Step(order, OrderStatus.Confirmed, placed.AddMinutes(2), k);
                if (i % 2 == 0) Step(order, OrderStatus.Preparing, placed.AddMinutes(4), k);
                orders.Add(order);
            }
        }

        // A few orders waiting for the kitchen, one waiting for a shipper and one on the road.
        var td = hubs.Single(h => h.Code == "TD");
        var d1 = hubs.Single(h => h.Code == "D1");
        var kTd = kitchen.First(s => s.HubId == td.Id);
        var kD1 = kitchen.First(s => s.HubId == d1.Id);
        for (var i = 0; i < 2; i++)
        {
            var o = Build(db, pricing, rnd, td, items, locals, tourists, vouchers, nowLocal.AddMinutes(-3 - i * 2), false, 0.2m);
            if (o is not null) orders.Add(o);
        }
        var ready = Build(db, pricing, rnd, td, items, locals, tourists, vouchers, nowLocal.AddMinutes(-35), false, 0.2m)!;
        Step(ready, OrderStatus.Confirmed, nowLocal.AddMinutes(-33), kTd);
        Step(ready, OrderStatus.Preparing, nowLocal.AddMinutes(-31), kTd);
        Step(ready, OrderStatus.Ready, nowLocal.AddMinutes(-18), kTd);
        orders.Add(ready);
        var onRoad = Build(db, pricing, rnd, d1, items, locals, tourists, vouchers, nowLocal.AddMinutes(-50), false, 0.85m, forceCod: true)!;
        Step(onRoad, OrderStatus.Confirmed, nowLocal.AddMinutes(-48), kD1);
        Step(onRoad, OrderStatus.Preparing, nowLocal.AddMinutes(-46), kD1);
        Step(onRoad, OrderStatus.Ready, nowLocal.AddMinutes(-28), kD1);
        onRoad.ShipperId = shippers[1].Id;
        Step(onRoad, OrderStatus.OutForDelivery, nowLocal.AddMinutes(-22), shippers[1]);
        orders.Add(onRoad);

        db.Orders.AddRange(orders);
        await db.SaveChangesAsync(ct);
        foreach (var o in orders) o.Code = $"SB-{o.Snapshot.PlacedAtLocal:yy}-{o.Id:00000}";
        await db.SaveChangesAsync(ct);
    }

    private static Order? Build(SaigonBiteDbContext db, PricingService pricing, Random rnd, Hub hub, List<MenuItem> items,
                                List<LocalCustomer> locals, List<ForeignTourist> tourists, List<Voucher> vouchers,
                                DateTime placedLocal, bool rainyEvening, decimal load, bool forceCod = false)
    {
        var areas = hub.Distances.Where(d => d.DistanceKm <= Rules.MaxDistanceKm).ToList();
        if (areas.Count == 0) return null;
        var area = areas[rnd.Next(areas.Count)];
        Customer customer = rnd.NextDouble() < 0.74 ? locals[rnd.Next(locals.Count)] : tourists[rnd.Next(tourists.Count)];

        var brandIds = hub.HubBrands.Select(b => b.BrandId).ToList();
        var menu = items.Where(i => brandIds.Contains(i.BrandId)).ToList();
        var lines = new List<(MenuItem Item, int Qty)>();
        var target = rnd.Next(1, 4);
        while (lines.Count < target || lines.Sum(l => l.Item.Price * l.Qty) < PricingService.MinimumSubtotal)
        {
            var item = menu[rnd.Next(menu.Count)];
            if (lines.Any(l => l.Item.Id == item.Id)) continue;
            lines.Add((item, rnd.NextDouble() < 0.7 ? 1 : 2));
            if (lines.Count >= 6) break;
        }

        var subtotal = lines.Sum(l => l.Item.Price * l.Qty);
        var rain = rainyEvening && placedLocal.Hour >= 16;
        Voucher? voucher = null;
        if (rnd.NextDouble() < 0.18)
        {
            var candidates = vouchers.Where(v => subtotal >= v.MinSubtotal).ToList();
            if (candidates.Count > 0) voucher = candidates[rnd.Next(candidates.Count)];
        }

        var quote = pricing.Quote(new PriceRequest
        {
            Lines = lines.Select(l => new PriceLine(l.Item.Id, l.Item.Name, l.Item.Price, l.Qty, true, l.Item.BrandId)).ToList(),
            HubBrandIds = brandIds,
            DistanceKm = area.DistanceKm,
            PlacedAtLocal = placedLocal,
            HubLoad = load,
            HeavyRain = rain,
            Vouchers = voucher is null ? Array.Empty<VoucherInfo>()
                : new[] { new VoucherInfo(voucher.Code, voucher.Type, voucher.Value, voucher.MaxDiscount, voucher.MinSubtotal,
                                          DateOnly.MinValue, DateOnly.MaxValue, true) }
        });

        var method = PickMethod(rnd, customer, quote.Breakdown.Total, forceCod);
        var order = new Order
        {
            Code = $"TMP-{Guid.NewGuid():N}"[..20],
            Customer = customer,
            HubId = hub.Id,
            DeliveryAreaId = area.DeliveryAreaId,
            DeliveryAddress = area.DeliveryArea.Address,
            DistanceKm = area.DistanceKm,
            PaymentMethod = method,
            VoucherId = quote.AppliedVoucherCode is null ? null : voucher!.Id,
            VoucherCode = quote.AppliedVoucherCode,
            Snapshot = new PriceSnapshot { PlacedAtLocal = placedLocal, HubLoad = load, HeavyRain = rain },
            Price = quote.Breakdown,
            PlacedAtUtc = VietnamClock.ToUtc(placedLocal),
            Status = OrderStatus.Placed,
            Lines = lines.Select(l => new OrderLine
            {
                MenuItemId = l.Item.Id, ItemName = l.Item.Name, BrandCategory = l.Item.Brand.Category,
                UnitPrice = l.Item.Price, Quantity = l.Qty, LineTotal = l.Item.Price * l.Qty
            }).ToList(),
            Payment = new Payment
            {
                Method = method, Amount = quote.Breakdown.Total, CreatedAtUtc = VietnamClock.ToUtc(placedLocal),
                Status = method == PaymentMethod.CashOnDelivery ? PaymentStatus.Pending : PaymentStatus.Paid,
                PaidAtUtc = method == PaymentMethod.CashOnDelivery ? null : VietnamClock.ToUtc(placedLocal),
                ProviderReference = method == PaymentMethod.CashOnDelivery ? null : $"{method.ToString().ToUpperInvariant()}-SIM-{rnd.Next(100000, 999999)}",
                CaptureId = method == PaymentMethod.PayPal ? $"SIMCAP{rnd.Next(10000000, 99999999)}" : null,
                AmountUsd = method == PaymentMethod.PayPal ? Math.Round(quote.Breakdown.Total / 26_350m, 2) : null
            }
        };
        order.History.Add(new OrderStatusHistory
        {
            FromStatus = null, ToStatus = OrderStatus.Placed, ActorUserId = customer.Id, ActorRole = UserRole.Customer,
            ActorName = customer.FullName, AtLocal = placedLocal, AtUtc = VietnamClock.ToUtc(placedLocal)
        });
        return order;
    }

    private static PaymentMethod PickMethod(Random rnd, Customer customer, decimal total, bool forceCod)
    {
        if (forceCod) return PaymentMethod.CashOnDelivery;
        var r = rnd.NextDouble();
        var method = customer is LocalCustomer
            ? r < 0.45 ? PaymentMethod.CashOnDelivery : r < 0.80 ? PaymentMethod.MoMo : PaymentMethod.VnPay
            : r < 0.45 ? PaymentMethod.PayPal : r < 0.80 ? PaymentMethod.ApplePay : PaymentMethod.CashOnDelivery;
        if (method == PaymentMethod.CashOnDelivery && total > 1_000_000m)
            method = customer is LocalCustomer ? PaymentMethod.MoMo : PaymentMethod.ApplePay;
        return method;
    }

    private static void Deliver(Order o, Random rnd, User? kitchen, User shipper, double prepMean, bool fail)
    {
        var t = o.Snapshot.PlacedAtLocal;
        Step(o, OrderStatus.Confirmed, t = t.AddMinutes(rnd.Next(1, 4)), kitchen);
        Step(o, OrderStatus.Preparing, t = t.AddMinutes(rnd.Next(1, 3)), kitchen);
        var prep = Math.Max(5, prepMean - 2 + rnd.NextDouble() * 4 + (rnd.NextDouble() - 0.5) * 6);
        Step(o, OrderStatus.Ready, t = t.AddMinutes(prep), kitchen);
        o.ShipperId = shipper.Id;
        Step(o, OrderStatus.OutForDelivery, t = t.AddMinutes(rnd.Next(3, 9)), shipper);
        if (fail)
        {
            Step(o, OrderStatus.Failed, t.AddMinutes(rnd.Next(15, 30)), shipper, "Customer unreachable");
            o.Payment!.Status = o.PaymentMethod == PaymentMethod.CashOnDelivery ? PaymentStatus.Failed : PaymentStatus.Refunded;
            if (o.Payment.Status == PaymentStatus.Refunded) o.Payment.RefundedAtUtc = VietnamClock.ToUtc(t.AddMinutes(30));
            else o.Payment.FailureReason = "Delivery failed – no cash collected";
            return;
        }
        if (o.PaymentMethod == PaymentMethod.CashOnDelivery)
        {
            o.CashConfirmed = true;
            o.Payment!.Status = PaymentStatus.Paid;
            o.Payment.PaidAtUtc = VietnamClock.ToUtc(t.AddMinutes(20));
            o.Payment.ProviderReference = "COD";
        }
        Step(o, OrderStatus.Delivered, t.AddMinutes(rnd.Next(12, 28)), shipper);
    }

    private static void Cancel(Order o, Random rnd, User? kitchen)
    {
        var t = o.Snapshot.PlacedAtLocal;
        if (rnd.NextDouble() < 0.3 && kitchen is not null)
        {
            Step(o, OrderStatus.Cancelled, t.AddMinutes(rnd.Next(1, 5)), kitchen, "Out of an ingredient");
            o.CancelReason = "Out of an ingredient";
        }
        else
        {
            if (rnd.NextDouble() < 0.4) Step(o, OrderStatus.Confirmed, t = t.AddMinutes(2), kitchen);
            o.History.Add(new OrderStatusHistory
            {
                FromStatus = o.Status, ToStatus = OrderStatus.Cancelled, ActorUserId = o.Customer.Id, ActorRole = UserRole.Customer,
                ActorName = o.Customer.FullName, AtLocal = t.AddMinutes(3), AtUtc = VietnamClock.ToUtc(t.AddMinutes(3))
            });
            o.Status = OrderStatus.Cancelled;
        }
        if (o.Payment!.Status == PaymentStatus.Paid)
        {
            o.Payment.Status = PaymentStatus.Refunded;
            o.Payment.RefundedAtUtc = VietnamClock.ToUtc(t.AddMinutes(5));
            o.Payment.RefundId = $"SIMREF{rnd.Next(10000000, 99999999)}";
        }
        else
        {
            o.Payment.Status = PaymentStatus.Failed;
            o.Payment.FailureReason = "Order cancelled before payment";
        }
    }

    private static void Step(Order o, OrderStatus to, DateTime atLocal, User? actor, string? note = null)
    {
        o.History.Add(new OrderStatusHistory
        {
            FromStatus = o.Status, ToStatus = to, ActorUserId = actor?.Id, ActorRole = actor?.Role,
            ActorName = actor?.FullName ?? "System", AtLocal = atLocal, AtUtc = VietnamClock.ToUtc(atLocal), Note = note
        });
        o.Status = to;
    }

    private static TimeSpan RandomTime(Random rnd)
    {
        // Busy at lunch and dinner, quieter in the afternoon.
        var slots = new[] { 10, 11, 11, 12, 12, 12, 13, 14, 15, 16, 17, 18, 18, 18, 19, 19, 20, 21 };
        return new TimeSpan(slots[rnd.Next(slots.Length)], rnd.Next(0, 60), rnd.Next(0, 60));
    }
}
