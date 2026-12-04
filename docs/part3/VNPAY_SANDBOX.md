# VNPay Sandbox cho SaigonBite G7

## Đăng ký merchant test

Mở [trang đăng ký VNPay Sandbox](https://sandbox.vnpaytest.vn/devreg/) và điền:

| Ô | Giá trị |
| --- | --- |
| Tên Website / Thương hiệu | `SaigonBite G7` |
| Địa chỉ Website | `https://saigonbite-g7.azurewebsites.net` |
| Email đăng ký | Email của thành viên phụ trách kết nối |
| IPN URL | `https://saigonbite-g7.azurewebsites.net/checkout/vnpay/ipn` |

IPN là đường dẫn VNPay gọi để ghi nhận kết quả vào ứng dụng. Bản có route này cần được triển khai nếu form đăng ký kiểm tra khả năng truy cập. Sau khi nhận email, giữ `vnp_HashSecret` trong Application Settings của Azure App Service. Dùng terminal Sandbox đăng ký với IPN Azure để kết quả thanh toán được gửi đúng máy chủ.

## Cấu hình Azure App Service

| Biến môi trường | Giá trị |
| --- | --- |
| `VnPay__TmnCode` | `vnp_TmnCode` do VNPay cấp |
| `VnPay__HashSecret` | `vnp_HashSecret` do VNPay cấp |
| `VnPay__ReturnUrl` | `https://saigonbite-g7.azurewebsites.net/checkout/vnpay/return` |
| `VnPay__RefundIpAddress` | IP máy chủ gửi yêu cầu hoàn tiền, theo thông tin từ hosting |

Giữ lại kết nối SQL Server và các thiết lập hiện có khi cập nhật cấu hình. Sandbox dùng đồng hồ thực của máy chủ. Ứng dụng dùng luồng mô phỏng VNPay khi cả bốn biến đều bỏ trống.

Riêng buổi demo, đặt `VnPay__DeferCancellationRefundForDemo=true` để hủy ngay đơn đã thanh toán qua VNPay Sandbox và ghi nhận **Chờ hoàn tiền**. Khi bật chế độ này, thao tác hủy không gửi yêu cầu hoàn tiền. Khoản hoàn cần được xử lý riêng trong portal Sandbox. Mặc định chế độ này tắt.

## Kiểm tra với cổng Sandbox

1. Mở [trang dùng thử](https://saigonbite-g7.azurewebsites.net/demo), chọn vai khách nội địa và chọn **VNPay Sandbox** ở checkout.
2. Trên trang Sandbox, dùng thẻ thử nghiệm theo [tài liệu chính thức](https://sandbox.vnpayment.vn/apis/docs/gioi-thieu/). Khi quay về Azure, kiểm tra chi tiết đơn có trạng thái **Đã thanh toán** và mã giao dịch. Ứng dụng ghi nhận thanh toán sau khi nhận IPN hợp lệ.
3. Hủy đơn đã thanh toán khi còn được phép hủy để gửi yêu cầu hoàn tiền. Nếu cổng trả trạng thái xử lý, dùng portal merchant để kiểm tra kết quả cuối. Ứng dụng hiện lưu kết quả lần gửi yêu cầu và không đồng bộ trạng thái hoàn tiền tiếp theo.
4. Lưu ảnh trang Sandbox và chi tiết đơn có mã giao dịch. Cập nhật RTM, báo cáo và demo theo cổng đã kiểm chứng.

[Đặc tả PAY, Return URL và IPN](https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html) · [Đặc tả hoàn tiền](https://sandbox.vnpayment.vn/apis/docs/truy-van-hoan-tien/querydr&refund.html)
