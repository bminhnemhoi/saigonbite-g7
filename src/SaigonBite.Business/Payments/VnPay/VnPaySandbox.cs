using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SaigonBite.Business.Common;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Payments.VnPay;

public sealed class VnPayOptions
{
    public const string Section = "VnPay";
    public string TmnCode { get; set; } = "";
    public string HashSecret { get; set; } = "";
    public string ReturnUrl { get; set; } = "";
    public string RefundIpAddress { get; set; } = "";
    public bool DeferCancellationRefundForDemo { get; set; }
    public bool IsConfigured => TmnCode.Length == 8 && !string.IsNullOrWhiteSpace(HashSecret)
        && Uri.TryCreate(ReturnUrl, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps
        && IPAddress.TryParse(RefundIpAddress, out _);

    public static bool IsDisabled(VnPayOptions options) =>
        string.IsNullOrEmpty(options.TmnCode) && string.IsNullOrEmpty(options.HashSecret)
        && string.IsNullOrEmpty(options.ReturnUrl) && string.IsNullOrEmpty(options.RefundIpAddress);
}

public sealed record VnPayNotification(int OrderId, string Reference, long Amount, bool Paid, string TransactionNo);

public sealed class VnPaySandbox(IOptions<VnPayOptions> options, HttpClient http, IClock clock)
{
    private const string PaymentUrl = "https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html";
    private const string RefundUrl = "https://sandbox.vnpayment.vn/merchant_webapi/api/transaction";
    private const string Version = "2.1.0";
    private readonly VnPayOptions _options = options.Value;
    private static readonly string[] RefundResponseFields =
    [
        "vnp_ResponseId", "vnp_Command", "vnp_ResponseCode", "vnp_Message", "vnp_TmnCode",
        "vnp_TxnRef", "vnp_Amount", "vnp_BankCode", "vnp_PayDate", "vnp_TransactionNo",
        "vnp_TransactionType", "vnp_TransactionStatus", "vnp_OrderInfo"
    ];

    public bool IsConfigured => _options.IsConfigured;

    public PaymentResult Start(Order order, string? clientIp)
    {
        var amount = MinorUnits(order.Price.Total);
        if (!IsConfigured || amount is <= 0 or > 999_999_999_999 || !IPAddress.TryParse(clientIp, out var ip))
            return new PaymentResult(PaymentStatus.Failed, FailureReason: "VNPay Sandbox configuration, client IP or amount is invalid.");

        var reference = $"V{order.Id:D10}{Guid.NewGuid():N}"[..27];
        var created = VietnamClock.ToVietnam(order.Payment!.CreatedAtUtc);
        var fields = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Version"] = Version,
            ["vnp_Command"] = "pay",
            ["vnp_TmnCode"] = _options.TmnCode,
            ["vnp_Amount"] = amount.ToString(CultureInfo.InvariantCulture),
            ["vnp_CreateDate"] = Date(created),
            ["vnp_ExpireDate"] = Date(created.AddMinutes(15)),
            ["vnp_CurrCode"] = "VND",
            ["vnp_IpAddr"] = ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4().ToString() : ip.ToString(),
            ["vnp_Locale"] = "vn",
            ["vnp_OrderInfo"] = $"Thanh toan don hang {order.Code}",
            ["vnp_OrderType"] = "other",
            ["vnp_ReturnUrl"] = _options.ReturnUrl,
            ["vnp_TxnRef"] = reference
        };
        var query = CanonicalQuery(fields);
        return new PaymentResult(PaymentStatus.ApprovalRequired, reference, $"{PaymentUrl}?{query}&vnp_SecureHash={Sign(query)}");
    }

    public VnPayNotification? ReadNotification(IReadOnlyDictionary<string, string> query)
    {
        if (!IsConfigured || !query.TryGetValue("vnp_SecureHash", out var signature)
            || !MatchesSignature(CanonicalQuery(query), signature)
            || query.GetValueOrDefault("vnp_TmnCode") != _options.TmnCode
            || !query.TryGetValue("vnp_TxnRef", out var reference) || reference.Length != 27 || reference[0] != 'V'
            || !int.TryParse(reference.AsSpan(1, 10), NumberStyles.None, CultureInfo.InvariantCulture, out var orderId) || orderId <= 0
            || !long.TryParse(query.GetValueOrDefault("vnp_Amount"), NumberStyles.None, CultureInfo.InvariantCulture, out var amount)
            || !query.TryGetValue("vnp_ResponseCode", out var response)
            || !query.TryGetValue("vnp_TransactionStatus", out var status))
            return null;

        var paid = response == "00" && status == "00";
        var transactionNo = query.GetValueOrDefault("vnp_TransactionNo") ?? "";
        if (paid && (transactionNo.Length is < 1 or > 15 || !transactionNo.All(char.IsAsciiDigit)))
            return null;
        return new VnPayNotification(orderId, reference, amount, paid, transactionNo);
    }

    public async Task<PaymentResult> RefundAsync(Payment payment, CancellationToken ct)
    {
        if (!IsConfigured || payment.ProviderReference is null || payment.CaptureId is null)
            throw RefundUnavailable();

        var amount = MinorUnits(payment.Amount).ToString(CultureInfo.InvariantCulture);
        var fields = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_RequestId"] = $"R{payment.ProviderReference}",
            ["vnp_Version"] = Version,
            ["vnp_Command"] = "refund",
            ["vnp_TmnCode"] = _options.TmnCode,
            ["vnp_TransactionType"] = "02",
            ["vnp_TxnRef"] = payment.ProviderReference,
            ["vnp_Amount"] = amount,
            ["vnp_TransactionNo"] = payment.CaptureId,
            ["vnp_TransactionDate"] = Date(VietnamClock.ToVietnam(payment.CreatedAtUtc)),
            ["vnp_CreateBy"] = "SaigonBite",
            ["vnp_CreateDate"] = Date(clock.VietnamNow),
            ["vnp_IpAddr"] = _options.RefundIpAddress,
            ["vnp_OrderInfo"] = $"Hoan tien don hang {payment.ProviderReference}"
        };
        fields["vnp_SecureHash"] = Sign(string.Join('|', fields.Values));

        try
        {
            using var response = await http.PostAsJsonAsync(RefundUrl, fields, ct);
            response.EnsureSuccessStatusCode();
            using var body = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: ct);
            if (body is null || body.RootElement.ValueKind != JsonValueKind.Object)
                throw RefundUnavailable();

            var json = body.RootElement;
            string Get(string key) => json.TryGetProperty(key, out var value) && value.ValueKind != JsonValueKind.Null
                ? value.ToString() : "";

            var refundId = Get("vnp_TransactionNo");
            var status = Get("vnp_TransactionStatus");
            if (!MatchesSignature(string.Join('|', RefundResponseFields.Select(Get)), Get("vnp_SecureHash"))
                || Get("vnp_ResponseCode") != "00" || status is not ("00" or "05" or "06")
                || Get("vnp_TmnCode") != _options.TmnCode || Get("vnp_TxnRef") != payment.ProviderReference
                || Get("vnp_Amount") != amount || Get("vnp_TransactionType") != "02"
                || refundId.Length is < 1 or > 15 || !refundId.All(char.IsAsciiDigit))
                throw RefundUnavailable();

            return new PaymentResult(status == "00" ? PaymentStatus.Refunded : PaymentStatus.RefundPending, refundId);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
                                   || ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            throw RefundUnavailable();
        }
    }

    public static long MinorUnits(decimal amount) => decimal.ToInt64(amount * 100);

    private static string Date(DateTime date) => date.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);

    private static BusinessRuleException RefundUnavailable() => new("FR23",
        "VNPay has not confirmed the refund. Check the Sandbox merchant portal before retrying.",
        "VNPay chưa xác nhận hoàn tiền. Kiểm tra cổng Sandbox của VNPay trước khi thử lại.");

    private static string CanonicalQuery(IEnumerable<KeyValuePair<string, string>> fields) =>
        string.Join('&', fields.Where(field => field.Key.StartsWith("vnp_", StringComparison.Ordinal)
                && field.Key is not ("vnp_SecureHash" or "vnp_SecureHashType") && field.Value.Length > 0)
            .OrderBy(field => field.Key, StringComparer.Ordinal)
            .Select(field => $"{WebUtility.UrlEncode(field.Key)}={WebUtility.UrlEncode(field.Value)}"));

    private string Sign(string payload) =>
        Convert.ToHexString(HMACSHA512.HashData(Encoding.UTF8.GetBytes(_options.HashSecret), Encoding.UTF8.GetBytes(payload)))
            .ToLowerInvariant();

    private bool MatchesSignature(string payload, string signature) => signature.Length == 128
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Sign(payload)), Encoding.UTF8.GetBytes(signature.ToLowerInvariant()));
}
