using System.Globalization;
using SaigonBite.Data.Entities;

namespace SaigonBite.Web.Infrastructure;

// English / Vietnamese toggle for every screen (NFR3). Views write both texts side by side: @L["Chọn bếp", "Choose a hub"].
// The choice is a cookie; the default follows the signed-in customer (Local -> vi, Tourist -> en), then Vietnamese.
public sealed class Lang
{
    public const string Cookie = "sb_lang";
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");

    public Lang(IHttpContextAccessor http)
    {
        var ctx = http.HttpContext;
        var cookie = ctx?.Request.Cookies[Cookie];
        var claim = ctx?.User.FindFirst(AppClaims.Language)?.Value;
        Code = cookie is "vi" or "en" ? cookie : claim is "vi" or "en" ? claim : "vi";
    }

    public string Code { get; }
    public bool IsVi => Code == "vi";
    public CultureInfo Culture => IsVi ? Vi : En;

    public string this[string vi, string en] => IsVi ? vi : en;
    public string DisplayName(string value) => value.Replace(" · ", ", ").Replace("·", " ");

    public string Money(decimal vnd) =>
        IsVi ? vnd.ToString("#,0", Vi) + "đ" : vnd.ToString("#,0", En) + " ₫";

    // Intermediate amounts (e.g. a 10% voucher of 100,001 = 10,000.1) are shown with their decimals, never rounded (BR11).
    public string MoneyExact(decimal vnd) =>
        vnd == Math.Round(vnd) ? Money(vnd) : IsVi ? vnd.ToString("#,0.##", Vi) + "đ" : vnd.ToString("#,0.##", En) + " ₫";

    public string Km(decimal km) => km.ToString("0.0#", Culture) + " km";
    public string Percent(decimal ratio) => (ratio * 100).ToString(ratio * 100 % 1 == 0 ? "0" : "0.0#", Culture) + "%";
    public string Time(DateTime local) => local.ToString("HH:mm", Culture);
    public string DateTimeShort(DateTime local) => local.ToString(IsVi ? "HH:mm dd/MM/yyyy" : "HH:mm, d MMM yyyy", Culture);
    public string Date(DateOnly d) => d.ToString(IsVi ? "dd/MM/yyyy" : "d MMM yyyy", Culture);

    public string Status(OrderStatus s) => s switch
    {
        OrderStatus.Placed => this["Đã đặt", "Placed"],
        OrderStatus.Confirmed => this["Bếp đã nhận", "Confirmed"],
        OrderStatus.Preparing => this["Đang nấu", "Preparing"],
        OrderStatus.Ready => this["Chờ shipper", "Ready"],
        OrderStatus.OutForDelivery => this["Đang giao", "Out for delivery"],
        OrderStatus.Delivered => this["Đã giao", "Delivered"],
        OrderStatus.Cancelled => this["Đã hủy", "Cancelled"],
        OrderStatus.Failed => this["Giao thất bại", "Failed"],
        _ => s.ToString()
    };

    public string StatusPill(OrderStatus s) => s switch
    {
        OrderStatus.Delivered => "pill-green",
        OrderStatus.Cancelled or OrderStatus.Failed => "pill-red",
        OrderStatus.Placed => "pill-blue",
        OrderStatus.Ready or OrderStatus.OutForDelivery => "pill-amber",
        _ => "pill-chili"
    };

    public string Method(PaymentMethod m) => m switch
    {
        PaymentMethod.CashOnDelivery => this["Tiền mặt (COD)", "Cash on delivery"],
        PaymentMethod.MoMo => this["Ví MoMo", "MoMo e-wallet"],
        PaymentMethod.VnPay => "VNPay QR",
        PaymentMethod.ApplePay => "Apple Pay",
        PaymentMethod.PayPal => "PayPal",
        PaymentMethod.ZaloPay => this["Ví ZaloPay", "ZaloPay e-wallet"],
        _ => m.ToString()
    };

    public string PaymentStatus(PaymentStatus s) => s switch
    {
        Data.Entities.PaymentStatus.Pending => this["Chờ thu tiền", "Pending"],
        Data.Entities.PaymentStatus.ApprovalRequired => this["Chờ duyệt PayPal", "Waiting for PayPal approval"],
        Data.Entities.PaymentStatus.Paid => this["Đã thanh toán", "Paid"],
        Data.Entities.PaymentStatus.Failed => this["Không thu tiền", "Not charged"],
        Data.Entities.PaymentStatus.Refunded => this["Đã hoàn tiền", "Refunded"],
        Data.Entities.PaymentStatus.RefundPending => this["Đang xử lý hoàn tiền", "Refund in progress"],
        _ => s.ToString()
    };

    public string Role(UserRole r) => r switch
    {
        UserRole.Admin => "System Admin",
        UserRole.KitchenStaff => this["Nhân viên bếp", "Kitchen staff"],
        UserRole.Shipper => "Shipper",
        _ => this["Khách hàng", "Customer"]
    };
}
