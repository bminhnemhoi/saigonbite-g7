using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using SaigonBite.Business.Common;
using SaigonBite.Business.Payments.VnPay;
using SaigonBite.Data.Entities;

namespace SaigonBite.Tests.Payments;

public sealed class VnPaySandboxTests
{
    private readonly VnPayOptions _options = new()
    {
        TmnCode = Guid.NewGuid().ToString("N")[..8],
        HashSecret = Guid.NewGuid().ToString("N"),
        ReturnUrl = "https://example.com/checkout/vnpay/return",
        RefundIpAddress = "192.0.2.1"
    };

    [Fact]
    public void NotificationRejectsChangedAmount()
    {
        using var http = new HttpClient();
        var sandbox = Create(http);
        var query = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Amount"] = "20500000",
            ["vnp_OrderInfo"] = "Thanh toan don hang SB-26-00012",
            ["vnp_ResponseCode"] = "00",
            ["vnp_TmnCode"] = _options.TmnCode,
            ["vnp_TransactionNo"] = "14226112",
            ["vnp_TransactionStatus"] = "00",
            ["vnp_TxnRef"] = "V0000000012abcdefghijklmnop"
        };
        var canonical = string.Join('&', query.Select(field => $"{field.Key}={WebUtility.UrlEncode(field.Value)}"));
        query["vnp_SecureHash"] = Sign(canonical);

        var notification = Assert.IsType<VnPayNotification>(sandbox.ReadNotification(query));
        Assert.Equal((12, 20500000L, true), (notification.OrderId, notification.Amount, notification.Paid));
        query["vnp_Amount"] = "200";
        Assert.Null(sandbox.ReadNotification(query));
    }

    [Theory]
    [InlineData("00", PaymentStatus.Refunded)]
    [InlineData("05", PaymentStatus.RefundPending)]
    public async Task RefundDistinguishesAcceptedAndFinished(string status, PaymentStatus expected)
    {
        const string reference = "V0000000012abcdefghijklmnop";
        var fields = new Dictionary<string, string>
        {
            ["vnp_ResponseId"] = "1",
            ["vnp_Command"] = "refund",
            ["vnp_ResponseCode"] = "00",
            ["vnp_Message"] = "Success",
            ["vnp_TmnCode"] = _options.TmnCode,
            ["vnp_TxnRef"] = reference,
            ["vnp_Amount"] = "20500000",
            ["vnp_BankCode"] = "NCB",
            ["vnp_PayDate"] = "20261130150000",
            ["vnp_TransactionNo"] = "13579246",
            ["vnp_TransactionType"] = "02",
            ["vnp_TransactionStatus"] = status,
            ["vnp_OrderInfo"] = $"Hoan tien don hang {reference}"
        };
        fields["vnp_SecureHash"] = Sign(string.Join('|', fields.Values));
        using var http = new HttpClient(new RefundGateway(fields, GetExpectedHash));
        var payment = new Payment
        {
            ProviderReference = reference, Amount = 205000, CaptureId = "14226112",
            CreatedAtUtc = new DateTime(2026, 11, 30, 7, 55, 0, DateTimeKind.Utc)
        };
        var result = await Create(http).RefundAsync(payment, CancellationToken.None);
        Assert.Equal(expected, result.Status);
        Assert.Equal("13579246", result.Reference);

        string GetExpectedHash() => Sign($"R{reference}|2.1.0|refund|{_options.TmnCode}|02|{reference}|20500000|14226112|20261130145500|SaigonBite|20261130150000|192.0.2.1|Hoan tien don hang {reference}");
    }

    private VnPaySandbox Create(HttpClient http) =>
        new(Options.Create(_options), http, new FixedClock(new DateTime(2026, 11, 30, 15, 0, 0)));

    private string Sign(string data) =>
        Convert.ToHexString(HMACSHA512.HashData(Encoding.UTF8.GetBytes(_options.HashSecret), Encoding.UTF8.GetBytes(data)));

    private sealed class RefundGateway(Dictionary<string, string> response, Func<string> expectedHash) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("sandbox.vnpayment.vn", request.RequestUri!.Host);
            var payload = await request.Content!.ReadFromJsonAsync<Dictionary<string, string>>(cancellationToken: cancellationToken);
            Assert.Equal(expectedHash().ToLowerInvariant(), payload!["vnp_SecureHash"]);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(response) };
        }
    }
}
