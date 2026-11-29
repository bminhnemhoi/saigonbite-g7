using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace SaigonBite.Business;

public sealed record PayPalOptions(string? ClientId, string? Secret, decimal VndPerUsd);

public sealed class PayPalSandboxStrategy(HttpClient client, PayPalOptions options) : IPaymentStrategy
{
    private static readonly Uri BaseUrl = new("https://api-m.sandbox.paypal.com/");
    public PaymentMethod Method => PaymentMethod.PayPal;

    public async Task<PaymentRecord> StartAsync(Guid operation, decimal total, Uri? returnUrl, Uri? cancelUrl, CancellationToken ct)
    {
        if (options.VndPerUsd <= 0 || returnUrl is null || cancelUrl is null)
            throw new OrderRuleException("FR36", "PayPal sandbox checkout is not configured.");

        decimal usd = Math.Round(total / options.VndPerUsd, 2, MidpointRounding.AwayFromZero);
        if (usd < 0.01m)
            throw new OrderRuleException("FR36", "Choose another payment method for this order total.");
        JsonElement result = await PostAsync("v2/checkout/orders", operation, "c", new
        {
            intent = "CAPTURE",
            purchase_units = new[] { new { amount = new { currency_code = "USD", value = usd.ToString("0.00", CultureInfo.InvariantCulture) } } },
            payment_source = new
            {
                paypal = new
                {
                    experience_context = new
                    {
                        return_url = returnUrl.AbsoluteUri,
                        cancel_url = cancelUrl.AbsoluteUri,
                        user_action = "PAY_NOW"
                    }
                }
            }
        }, ct);
        Uri approval = new(result.GetProperty("links").EnumerateArray()
            .First(link => link.GetProperty("rel").GetString() is "payer-action" or "approve")
            .GetProperty("href").GetString()!);
        if (approval.Scheme != Uri.UriSchemeHttps || approval.Host != "www.sandbox.paypal.com")
            throw new OrderRuleException("FR36", "PayPal returned an unexpected approval URL.");

        return new PaymentRecord(Method, PaymentStatus.Pending, result.GetProperty("id").GetString(),
            ApprovalUrl: approval, SandboxUsd: usd);
    }

    public async Task<PaymentRecord> CaptureAsync(Guid operation, PaymentRecord payment, string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token != payment.ExternalOrderId)
            throw new OrderRuleException("FR36", "The PayPal order does not match the checkout.");
        if (payment.Status == PaymentStatus.Paid)
            return payment;

        JsonElement result = await PostAsync($"v2/checkout/orders/{Uri.EscapeDataString(token)}/capture",
            operation, "a", new { }, ct);
        JsonElement capture = result.GetProperty("purchase_units")[0].GetProperty("payments").GetProperty("captures")[0];
        JsonElement amount = capture.GetProperty("amount");
        if (capture.GetProperty("status").GetString() != "COMPLETED"
            || amount.GetProperty("currency_code").GetString() != "USD"
            || !decimal.TryParse(amount.GetProperty("value").GetString(), CultureInfo.InvariantCulture, out decimal actual)
            || actual != payment.SandboxUsd)
            throw new OrderRuleException("FR36", "PayPal did not return a completed capture for the expected amount.");

        return payment with { Status = PaymentStatus.Paid, CaptureId = capture.GetProperty("id").GetString(), ApprovalUrl = null };
    }

    public async Task<PaymentRecord> RefundAsync(Guid operation, PaymentRecord payment, CancellationToken ct)
    {
        string capture = payment.CaptureId ?? throw new OrderRuleException("FR36", "The PayPal capture is missing.");
        JsonElement response = await PostAsync($"v2/payments/captures/{Uri.EscapeDataString(capture)}/refund",
            operation, "r", new { }, ct);
        if (response.GetProperty("status").GetString() != "COMPLETED")
            throw new OrderRuleException("FR36", "The PayPal refund has not completed yet.");

        return payment with { Status = PaymentStatus.Refunded, RefundId = response.GetProperty("id").GetString() };
    }

    private async Task<JsonElement> PostAsync(string path, Guid operation, string stage, object payload, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(options.ClientId) || string.IsNullOrWhiteSpace(options.Secret))
            throw new OrderRuleException("FR36", "PayPal sandbox credentials are not configured.");

        using HttpRequestMessage auth = new(HttpMethod.Post, new Uri(BaseUrl, "v1/oauth2/token"));
        auth.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{options.ClientId}:{options.Secret}")));
        auth.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" });
        using HttpResponseMessage token = await client.SendAsync(auth, ct);
        token.EnsureSuccessStatusCode();
        JsonElement credentials = await token.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);

        using HttpRequestMessage request = new(HttpMethod.Post, new Uri(BaseUrl, path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credentials.GetProperty("access_token").GetString());
        request.Headers.Add("PayPal-Request-Id", $"{operation:N}-{stage}");
        request.Headers.Add("Prefer", "return=representation");
        request.Content = JsonContent.Create(payload);
        using HttpResponseMessage response = await client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
    }
}
