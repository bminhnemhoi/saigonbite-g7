using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace SaigonBite.Business.Payments.PayPal;

public sealed class PayPalOptions
{
    public const string Section = "PayPal";

    public string BaseUrl { get; set; } = "https://api-m.sandbox.paypal.com";
    public string? ClientId { get; set; }
    public string? Secret { get; set; }

    // The sandbox does not take VND; the tourist sees the USD amount at this fixed demo rate.
    public decimal VndPerUsd { get; set; } = 26_350m;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(Secret);
}

public sealed record PayPalOrder(string Id, string Status, string? ApproveUrl);
public sealed record PayPalCapture(string Status, string? CaptureId);

public interface IPayPalClient
{
    bool IsConfigured { get; }
    Task<PayPalOrder> CreateOrderAsync(string reference, decimal amountUsd, string returnUrl, string cancelUrl, CancellationToken ct = default);
    Task<PayPalCapture> CaptureOrderAsync(string paypalOrderId, CancellationToken ct = default);
    Task<string> RefundCaptureAsync(string captureId, CancellationToken ct = default);
}

// PayPal REST API, Orders v2, sandbox (FR36). OAuth2 client credentials; the secret comes from user secrets, never from Git.
public sealed class PayPalClient : IPayPalClient
{
    private readonly HttpClient _http;
    private readonly PayPalOptions _options;
    private string? _token;
    private DateTime _tokenExpiresUtc;

    public PayPalClient(HttpClient http, IOptions<PayPalOptions> options)
    {
        _http = http;
        _options = options.Value;
        _http.BaseAddress = new Uri(_options.BaseUrl);
    }

    public bool IsConfigured => _options.IsConfigured;

    public async Task<PayPalOrder> CreateOrderAsync(string reference, decimal amountUsd, string returnUrl, string cancelUrl, CancellationToken ct = default)
    {
        var body = new
        {
            intent = "CAPTURE",
            purchase_units = new[]
            {
                new
                {
                    reference_id = reference,
                    description = $"SaigonBite order {reference}",
                    amount = new { currency_code = "USD", value = amountUsd.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) }
                }
            },
            payment_source = new
            {
                paypal = new
                {
                    experience_context = new
                    {
                        brand_name = "SaigonBite",
                        user_action = "PAY_NOW",
                        shipping_preference = "NO_SHIPPING",
                        return_url = returnUrl,
                        cancel_url = cancelUrl
                    }
                }
            }
        };
        using var req = await AuthorizedAsync(HttpMethod.Post, "/v2/checkout/orders", ct);
        req.Headers.Add("PayPal-Request-Id", $"create-{reference}-{Guid.NewGuid():N}");
        req.Content = JsonContent.Create(body);
        var json = await SendAsync(req, ct);
        var approve = json["links"]?.AsArray()
            .FirstOrDefault(l => l?["rel"]?.GetValue<string>() is "payer-action" or "approve")?["href"]?.GetValue<string>();
        return new PayPalOrder(json["id"]!.GetValue<string>(), json["status"]?.GetValue<string>() ?? "", approve);
    }

    public async Task<PayPalCapture> CaptureOrderAsync(string paypalOrderId, CancellationToken ct = default)
    {
        using var req = await AuthorizedAsync(HttpMethod.Post, $"/v2/checkout/orders/{paypalOrderId}/capture", ct);
        req.Headers.Add("PayPal-Request-Id", $"capture-{paypalOrderId}");
        req.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        var json = await SendAsync(req, ct);
        var capture = json["purchase_units"]?[0]?["payments"]?["captures"]?[0];
        return new PayPalCapture(capture?["status"]?.GetValue<string>() ?? json["status"]?.GetValue<string>() ?? "",
                                 capture?["id"]?.GetValue<string>());
    }

    public async Task<string> RefundCaptureAsync(string captureId, CancellationToken ct = default)
    {
        using var req = await AuthorizedAsync(HttpMethod.Post, $"/v2/payments/captures/{captureId}/refund", ct);
        req.Headers.Add("PayPal-Request-Id", $"refund-{captureId}");
        req.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        var json = await SendAsync(req, ct);
        return json["id"]!.GetValue<string>();
    }

    private async Task<HttpRequestMessage> AuthorizedAsync(HttpMethod method, string path, CancellationToken ct)
    {
        if (!IsConfigured) throw new InvalidOperationException("PayPal sandbox credentials are not configured.");
        if (_token is null || DateTime.UtcNow >= _tokenExpiresUtc)
        {
            using var tokenReq = new HttpRequestMessage(HttpMethod.Post, "/v1/oauth2/token");
            var basic = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_options.ClientId}:{_options.Secret}"));
            tokenReq.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);
            tokenReq.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" });
            var json = await SendAsync(tokenReq, ct);
            _token = json["access_token"]!.GetValue<string>();
            _tokenExpiresUtc = DateTime.UtcNow.AddSeconds(json["expires_in"]!.GetValue<int>() - 60);
        }
        var req = new HttpRequestMessage(method, path);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        return req;
    }

    private async Task<JsonNode> SendAsync(HttpRequestMessage req, CancellationToken ct)
    {
        using var res = await _http.SendAsync(req, ct);
        var text = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
            throw new PayPalException($"PayPal returned {(int)res.StatusCode}: {Truncate(text)}");
        return JsonNode.Parse(text) ?? throw new PayPalException("Empty response from PayPal.");
    }

    private static string Truncate(string s) => s.Length > 300 ? s[..300] : s;
}

public sealed class PayPalException : Exception
{
    public PayPalException(string message) : base(message) { }
}
