using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Business;
using SaigonBite.Data;

namespace SaigonBite.Tests;

public sealed class PayPalSandboxTests
{
    [Fact]
    public async Task CreatesCapturesAndRefundsUsingDistinctIdempotencyKeys()
    {
        using var handler = new SandboxHandler();
        using var http = new HttpClient(handler);
        var strategy = new PayPalSandboxStrategy(http, new PayPalOptions("test-client", "test-secret", 25_000));
        Guid operation = Guid.NewGuid();
        Uri returnUrl = new("https://example.test/return");
        Uri cancelUrl = new("https://example.test/cancel");

        PaymentRecord pending = await strategy.StartAsync(operation, 269_000, returnUrl, cancelUrl, default);
        Assert.Equal(PaymentStatus.Pending, pending.Status);
        Assert.Equal(10.76m, pending.SandboxUsd);
        Assert.Equal("TEST-ORDER", pending.ExternalOrderId);
        Assert.Equal("www.sandbox.paypal.com", pending.ApprovalUrl?.Host);

        await Assert.ThrowsAsync<OrderRuleException>(() => strategy.CaptureAsync(operation, pending, "OTHER-ORDER", default));
        PaymentRecord paid = await strategy.CaptureAsync(operation, pending, "TEST-ORDER", default);
        Assert.Equal(PaymentStatus.Paid, paid.Status);
        Assert.Equal("TEST-CAPTURE", paid.CaptureId);
        Assert.Null(paid.ApprovalUrl);

        PaymentRecord refunded = await strategy.RefundAsync(operation, paid, default);
        Assert.Equal(PaymentStatus.Refunded, refunded.Status);
        Assert.Equal("TEST-REFUND", refunded.RefundId);
        Assert.Equal(new[] { $"{operation:N}-c", $"{operation:N}-a", $"{operation:N}-r" }, handler.Keys);
    }

    [Fact]
    public async Task OrderPersistsPayPalCaptureAndRefundAndDoesNotRepeatCapture()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<SaigonBiteDbContext>().UseSqlite(connection).Options;
        using var handler = new SandboxHandler("10.80");
        using var http = new HttpClient(handler);
        var strategy = new PayPalSandboxStrategy(http, new PayPalOptions("test-client", "test-secret", 25_000));
        AppUser tourist = new() { Id = "buyer", OrderRole = OrderRole.Customer, CustomerType = CustomerType.Tourist };
        Guid orderId = Guid.NewGuid();
        Uri returnUrl = new("https://example.test/return");
        Uri cancelUrl = new("https://example.test/cancel");

        await using (var db = new SaigonBiteDbContext(options))
        {
            await db.Database.EnsureCreatedAsync();
            db.Hubs.Add(new KitchenHub { Id = 1, Capacity = 10, Latitude = 10.7725m, Longitude = 106.6980m });
            var item = new CatalogItem { HubId = 1, Name = "Dinner", BrandCategory = "Bếp Việt", Price = 300_000 };
            db.Catalog.Add(item);
            await db.SaveChangesAsync();
            var service = new OrderService(db, [strategy], strategy, TimeProvider.System);
            CheckoutRequest checkout = new(1, "Hotel, room 305", 1, null, PaymentMethod.PayPal, [new(item.Id, 1)]);
            Order order = await service.PlaceAsync(orderId, tourist, checkout, returnUrl, cancelUrl, default);
            Assert.Equal(PaymentStatus.Pending, order.ReadDetails().Payment.Status);
        }

        await using (var db = new SaigonBiteDbContext(options))
        {
            var service = new OrderService(db, [strategy], strategy, TimeProvider.System);
            await service.CaptureAsync(orderId, tourist, "TEST-ORDER", default);
            await service.CaptureAsync(orderId, tourist, "TEST-ORDER", default);
            db.ChangeTracker.Clear();
            Order paid = await db.Orders.SingleAsync();
            Assert.Equal(PaymentStatus.Paid, paid.ReadDetails().Payment.Status);
            Assert.Equal("TEST-CAPTURE", paid.ReadDetails().Payment.CaptureId);
            await service.TransitionAsync(orderId, OrderService.Actor(tourist), OrderStatus.Cancelled, false, null, default);
        }

        await using var final = new SaigonBiteDbContext(options);
        Order cancelled = await final.Orders.SingleAsync();
        PaymentRecord payment = cancelled.ReadDetails().Payment;
        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.Equal(PaymentStatus.Refunded, payment.Status);
        Assert.Equal("TEST-REFUND", payment.RefundId);
        Assert.Equal(3, handler.Keys.Count);
    }

    private sealed class SandboxHandler(string expectedAmount = "10.76") : HttpMessageHandler
    {
        public List<string> Keys { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("api-m.sandbox.paypal.com", request.RequestUri?.Host);
            Assert.Equal(HttpMethod.Post, request.Method);
            string path = request.RequestUri!.AbsolutePath;
            if (path == "/v1/oauth2/token")
            {
                Assert.Equal("Basic", request.Headers.Authorization?.Scheme);
                return Json("""{"access_token":"test-token"}""");
            }

            Assert.Equal("test-token", request.Headers.Authorization?.Parameter);
            Keys.Add(Assert.Single(request.Headers.GetValues("PayPal-Request-Id")));
            if (path == "/v2/checkout/orders")
            {
                using JsonDocument payload = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
                Assert.Equal(expectedAmount, payload.RootElement.GetProperty("purchase_units")[0]
                    .GetProperty("amount").GetProperty("value").GetString());
                return Json("""
                    {"id":"TEST-ORDER","links":[{"rel":"payer-action","href":"https://www.sandbox.paypal.com/checkoutnow?token=TEST-ORDER"}]}
                    """);
            }
            if (path == "/v2/checkout/orders/TEST-ORDER/capture")
                return Json($$$"""
                    {"purchase_units":[{"payments":{"captures":[{"id":"TEST-CAPTURE","status":"COMPLETED","amount":{"currency_code":"USD","value":"{{{expectedAmount}}}"}}]}}]}
                    """);
            Assert.Equal("/v2/payments/captures/TEST-CAPTURE/refund", path);
            return Json("""{"id":"TEST-REFUND","status":"COMPLETED"}""");
        }

        private static HttpResponseMessage Json(string content) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(content, Encoding.UTF8, "application/json")
        };
    }
}
