# Chấm thử SaigonBite

Mở `/demo` trên bản triển khai dành cho chấm bài. Bấm **Đặt món như khách nội địa** hoặc **Đặt món như khách du lịch**. Chọn **Thủ Đức** để xử lý cùng đơn ở Bếp. Thêm món đến mức tối thiểu hiển thị ở checkout, chọn **Thanh toán khi nhận** và bấm **Đặt đơn**.

1. Ở trang theo dõi, bấm **Đổi vai trò** rồi chọn vai ngay trong danh sách.
2. Vào **Bếp**, bấm **Nhận đơn**, **Bắt đầu nấu**, rồi **Báo sẵn sàng**.
3. Bấm **Đổi vai trò**, chọn **Quản trị**, rồi phân công **Shipper demo**. Bảng điều khiển quản trị có liên kết **R1 Doanh thu** và **R2 Sử dụng bếp**. UC2 nằm ở **Bếp & sức chứa**.
4. Đổi sang **Shipper**, xác nhận đã lấy món và thu tiền, rồi bấm **Giao xong**.
5. Đổi về vai khách đã đặt để xem trạng thái **Đã giao**. Chọn vai khách còn lại để thử đặt đơn thứ hai.

Ở checkout khách nội địa, **VNPay mô phỏng** thanh toán ngay trong app. Hủy khi đơn còn ở **Đã đặt** hoặc **Bếp đã nhận** để kiểm tra hoàn tiền mô phỏng. **VNPay Sandbox** chỉ hiện dưới tên đó nếu host đã cấu hình cổng thử nghiệm. Giao dịch Sandbox phải nhận xác nhận từ cổng mới được đánh dấu đã thanh toán.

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
