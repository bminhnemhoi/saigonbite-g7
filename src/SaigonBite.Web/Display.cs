using System.Globalization;
using SaigonBite.Business;

namespace SaigonBite.Web;

public static class Display
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    public static string Money(decimal value) => $"{value.ToString("#,0.##", Vietnamese)} ₫";

    public static string Status(OrderStatus status, bool english = false) => english ? status switch
    {
        OrderStatus.OutForDelivery => "Out for delivery",
        _ => status.ToString()
    } : status switch
    {
        OrderStatus.Placed => "Đã đặt",
        OrderStatus.Confirmed => "Đã xác nhận",
        OrderStatus.Preparing => "Đang chuẩn bị",
        OrderStatus.Ready => "Sẵn sàng",
        OrderStatus.OutForDelivery => "Đang giao",
        OrderStatus.Delivered => "Đã giao",
        OrderStatus.Cancelled => "Đã hủy",
        OrderStatus.Failed => "Giao thất bại",
        _ => status.ToString()
    };

    public static string Payment(PaymentMethod method, bool english = false) => method switch
    {
        PaymentMethod.Cod => english ? "Cash on delivery" : "Tiền mặt (COD)",
        PaymentMethod.VnPay => "VNPay",
        PaymentMethod.ApplePay => "Apple Pay",
        _ => method.ToString()
    };

    public static string PaymentState(PaymentStatus state, bool english = false) => english ? state.ToString() : state switch
    {
        PaymentStatus.Pending => "Chờ thanh toán",
        PaymentStatus.Paid => "Đã thanh toán",
        PaymentStatus.Refunded => "Đã hoàn tiền",
        PaymentStatus.Voided => "Đã hủy thanh toán",
        _ => state.ToString()
    };
}
