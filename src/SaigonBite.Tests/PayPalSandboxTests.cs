using System.Net;
using System.Text;
using System.Text.Json;
using SaigonBite.Business;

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

    private sealed class SandboxHandler : HttpMessageHandler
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
                Assert.Equal("10.76", payload.RootElement.GetProperty("purchase_units")[0]
                    .GetProperty("amount").GetProperty("value").GetString());
                return Json("""
                    {"id":"TEST-ORDER","links":[{"rel":"payer-action","href":"https://www.sandbox.paypal.com/checkoutnow?token=TEST-ORDER"}]}
                    """);
            }
            if (path == "/v2/checkout/orders/TEST-ORDER/capture")
                return Json("""
                    {"purchase_units":[{"payments":{"captures":[{"id":"TEST-CAPTURE","status":"COMPLETED","amount":{"currency_code":"USD","value":"10.76"}}]}}]}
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
