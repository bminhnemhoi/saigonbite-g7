SAIGONBITE | TEAM G7 | FINAL
Lê Xuân Khánh · 524H0055 · UC1 Đặt và quản lý đơn, R1 Doanh thu
Ngô Bình Minh · 524H0169 · UC2 Quản lý bếp và sức chứa, R2 Hiệu suất bếp

DÙNG THỬ
https://saigonbite-g7.azurewebsites.net/demo
Chọn khách nội địa, đặt đơn COD tại Bếp Thủ Đức, rồi dùng các nút trên đơn
để vào Bếp, phân công shipper và giao hàng. Thử lại với khách du lịch.
Trang dùng thử cũng mở trực tiếp Bếp & sức chứa, Tổng quan, R1 và R2.
Azure dùng thanh toán mô phỏng. Bằng chứng Sandbox và IPN đã ký ở lần
triển khai trước nằm trong mục 3.4.5. Hoàn tiền qua cổng chưa xác nhận.

MÃ NGUỒN CHÍNH THỨC
https://github.com/bminhnemhoi/saigonbite-g7
Tag v1.1.0 · https://github.com/bminhnemhoi/saigonbite-g7/releases/tag/v1.1.0

CHẠY LOCAL TRÊN WINDOWS
Cài Git, .NET 8 SDK và SQL Server Express LocalDB. Mở PowerShell mới.
Chạy từng dòng trong cùng cửa sổ, giữ cửa sổ mở khi sử dụng.
git clone --branch v1.1.0 https://github.com/bminhnemhoi/saigonbite-g7.git
cd saigonbite-g7
sqllocaldb start MSSQLLocalDB
$env:ConnectionStrings__SaigonBite = 'Server=(localdb)\MSSQLLocalDB;Database=SaigonBite_Final;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True'
$env:Grading__Enabled = 'true'
$env:Grading__PublicRoles = 'true'
$env:Grading__EndsUtc = [DateTimeOffset]::UtcNow.AddDays(1).ToString('o')
dotnet run --project src/SaigonBite.Web -- --urls http://localhost:5080

Nếu chưa có instance, chạy sqllocaldb create MSSQLLocalDB rồi chạy lại.
Lần đầu EF Core tự tạo bảng và nạp dữ liệu mẫu. Khi thấy “Now listening on”,
mở http://localhost:5080/demo. Dùng Ctrl+C để dừng. Với macOS/Linux,
xem phần kết nối SQL Server qua TCP trong README tiếng Việt ở tag:
https://github.com/bminhnemhoi/saigonbite-g7/blob/v1.1.0/README.md

HỒ SƠ
TeamG7_Final_Report.pdf – báo cáo gộp Parts 1–3, bookmark, phản hồi và Lessons Learnt.
SaigonBite_Part3_Demo.mp4 – video tiếng Việt, hai loại khách và hai báo cáo, 03:00.
Appendix.pdf – nhật ký AI, gồm cả giai đoạn dựng video cuối.
Part3/ – bản trích Part 3, slide, bản xác nhận đóng góp, mã test và log SQL Server.
