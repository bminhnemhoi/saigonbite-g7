# Chấm thử SaigonBite

[Mở trang dùng thử trên Azure](https://saigonbite-g7.azurewebsites.net/demo). Mỗi nút tự mở vai trò mẫu tương ứng.

## Đặt, xử lý và theo dõi cùng một đơn

1. Bấm **Đặt món như khách nội địa**. Chọn **Bếp Thủ Đức**, thêm **2 phở bò tái**, mở giỏ và chọn **Thanh toán khi nhận**. Bấm **Đặt đơn**.
2. Trên trang theo dõi, bấm **Mở đơn ở Bếp**. Bấm lần lượt **Nhận đơn**, **Bắt đầu nấu**, **Báo sẵn sàng**.
3. Bấm **Mở phân công shipper**. Kiểm tra dòng đơn được đánh dấu và bấm phân công **Shipper demo**.
4. Bấm **Mở đơn ở Shipper**. Xác nhận đã lấy món, xác nhận thu tiền, rồi bấm **Giao xong**.
5. Bấm **Xem đơn trên màn hình khách**. Kiểm tra cùng mã đơn đã chuyển sang **Đã giao**.

Nếu muốn xem lại, mở **Đổi vai trò → Trang dùng thử → Xem lại đơn vừa thử**. Để thử vai khách khác, vào lại trang dùng thử và bấm **Đặt món như khách du lịch**.

## Quản lý bếp và hai báo cáo

- **Bếp & sức chứa** mở danh sách bếp. Bấm **Sửa** tại một bếp để xem cấu hình sức chứa, thương hiệu và khoảng cách phục vụ.
- **Tổng quan vận hành** mở bảng điều khiển có bộ lọc thời gian và bếp.
- **Báo cáo doanh thu** mở R1. **Báo cáo hiệu suất bếp** mở R2. Có thể đổi khoảng ngày rồi áp dụng bộ lọc ở mỗi trang.

## Thử chỉnh sửa, hủy và hoàn tiền

Đặt thêm một đơn. Với **Thanh toán khi nhận**, bấm **Sửa món** hoặc **Hủy đơn** khi đơn còn ở **Đã đặt**. Với khách nội địa, chọn **VNPay mô phỏng** để thử thanh toán trong app, rồi hủy khi đơn còn ở **Đã đặt** để kiểm tra trạng thái **Đã hoàn tiền**. **VNPay Sandbox** chỉ xuất hiện khi host đã cấu hình cổng thử nghiệm. Giao dịch Sandbox cần xác nhận từ cổng trước khi được đánh dấu đã thanh toán.

## Cấu hình cho người vận hành

Dùng bản triển khai có database thử chứa toàn dữ liệu mẫu của nhóm. Cấu hình bằng biến môi trường hoặc trình quản trị host:

- `Seed__DemoData=true` và `Grading__Enabled=true`.
- `Grading__PublicRoles=true` mở các vai demo trực tiếp. Chỉ bật trên website dùng toàn bộ dữ liệu mẫu. Các trang tài khoản, món và voucher yêu cầu tài khoản quản trị thường.
- `Grading__EndsUtc` là thời điểm đóng quyền nội bộ, dạng ISO 8601 UTC. Các phiên demo hết quyền sau thời điểm này.
- Bật HTTPS và giữ cấu hình kho ASP.NET Data Protection keys qua các lần khởi động lại.
- VNPay Sandbox dùng cấu hình riêng mô tả trong `VNPAY_SANDBOX.md`.

Trên shared IIS, có thể để ba khóa Grading trong file riêng `grading.settings.json` ở thư mục ứng dụng (cùng cấp với DLL, bên ngoài `wwwroot`). Biến môi trường vẫn được ưu tiên. Giữ file này ở chế độ riêng tư.

Các tài khoản chấm được khởi tạo cùng DB demo và dùng Thủ Đức cho vai Bếp. Thoát công cụ chấm trên máy dùng chung bằng **Đăng xuất**. Sau đợt chấm, tắt `Grading__Enabled` trên hosting.

## Kiểm tra trước khi tạo release

1. Chạy unit tests và workflow Part 3 trên SQL Server. Kiểm tra E2E-09 (đổi vai trên một đơn) và E2E-10 (VNPay mô phỏng và hoàn tiền).
2. Kiểm tra cả VI/EN trên customer, Bếp, Quản trị và Shipper. Kiểm tra đặt và theo dõi đơn ở 360, 768 và 1280 CSS px.
3. Trên hosting, thử một lần thanh toán VNPay Sandbox rồi giữ ảnh cổng Sandbox và xác nhận IPN. Ghi tình trạng hoàn tiền Sandbox theo kết quả thực tế.
4. Dùng cùng tag, URL và bằng chứng khi cập nhật bộ file eLearning và Drive.
