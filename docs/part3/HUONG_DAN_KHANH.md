# Part 3 – Việc của Khánh (524H0055)

Hạn nộp: **6:30 sáng 30/11/2026**. Demo trực tiếp: **7:00 sáng 30/11/2026**.

Hướng dẫn này nằm trong repo: `docs/part3/HUONG_DAN_KHANH.md`. Code của cả nhóm đã chạy đủ: **151 unit test** và **8 test Playwright** đều đạt. Phần của Minh (nền tảng, UC2, dashboard Tier 4b, R2) đã nằm trên `main`. Phần **UC1 của Khánh** được tách thành **14 commit**, để Khánh đọc, chạy thử rồi **tự commit bằng tài khoản GitHub của mình**. Đề chấm "hơn 10 commit có nội dung mỗi người, chủ yếu trên use case của mình".

| # | Việc | Bắt buộc | Hạn đề xuất |
|---|---|---|---|
| 1 | Đọc hiểu và commit 14 phần UC1 | Có | trước 22:00 ngày 29/11 |
| 2 | Tạo PayPal sandbox app, nhập khóa, thử thanh toán thật | Có (Tier 4a) | trước 23:00 |
| 3 | Xác nhận nội dung Change Request thầy giao | Có | càng sớm càng tốt |
| 4 | Deploy lên MonsterASP.NET và gửi link cho Minh | Có | trước 1:00 ngày 30/11 |
| 5 | Tập demo UC1 và ký Contribution Statement | Có | trước 6:00 |

Có gì không được thì **báo Minh ngay** để kịp xử lý trước giờ nộp.

---

## 1. Đọc hiểu và commit phần UC1

### 1.1 Chuẩn bị (một lần)
1. Chấp nhận lời mời collaborator của repo (đã nhận rồi thì bỏ qua).
2. Cài **.NET 8 SDK** và **SQL Server** (Express hoặc Developer). Kiểm tra bằng `dotnet --version` (phải ra 8.x).
3. Lấy code:
   ```powershell
   git clone https://github.com/bminhnemhoi/saigonbite-g7.git
   cd saigonbite-g7
   git config user.name  "Lê Xuân Khánh"
   git config user.email "<email GitHub của Khánh>"
   ```
   Đã clone từ trước thì chạy `git pull` trên `main`.

### 1.2 Áp từng commit, đọc trước khi commit
```powershell
powershell -ExecutionPolicy Bypass -File handoff\khanh-uc1\apply-uc1.ps1 -Review
```
Script làm lần lượt cho từng commit:
1. Đưa thay đổi vào vùng staged.
2. In danh sách file thay đổi.
3. **Dừng chờ Khánh đọc.** Mở VS Code, vào Source Control, xem mục Staged Changes, hoặc gõ `git diff --cached`.
4. Bấm Enter để commit bằng tên của Khánh.

Hết 14 commit, script tự build và chạy 151 unit test. Phải thấy dòng `Passed! - Failed: 0, Passed: 151`. Sau đó:
```powershell
git push origin main
```

### 1.3 14 commit gồm những gì, cần hiểu điều gì

| # | Commit | Đọc kỹ ở đâu | Câu thầy có thể hỏi |
|---|---|---|---|
| 1 | PricingService | `src/SaigonBite.Business/Pricing/PricingService.cs`, hàm `Quote` | Thứ tự BR10? Vì sao chỉ làm tròn 1 lần? |
| 2 | Test EP/BVA T-01…T-55 | `tests/.../Pricing/PricingServiceTests.cs` | Chọn giá trị biên thế nào (49.999/50.000…)? |
| 3 | State machine | `Orders/OrderStateMachine.cs`, mảng `Rules` | Ai được chuyển từ Placed sang Cancelled? |
| 4 | Test chuyển trạng thái | `OrderStateMachineTests.cs` (S-01…S-15) | Vì sao chặn ở server mà không chỉ ẩn nút? |
| 5 | Strategy thanh toán | `Payments/PaymentContracts.cs`, `PaymentStrategyResolver.cs` | Resolver chọn phương thức theo `Group` thế nào? |
| 6 | PayPal sandbox (Tier 4a) | `Payments/PayPal/PayPalClient.cs`, `PayPalSandboxStrategy.cs` | Luồng create → approve → capture → refund? |
| 7 | Đặt đơn trong 1 transaction | `Orders/OrderService.cs`, `PlaceAsync` | Thanh toán lỗi thì dữ liệu ra sao (rollback)? |
| 8 | Checkout | `Controllers/CheckoutController.cs`, `Views/Checkout/Index.cshtml` | Vì sao khóa Apple Pay với khách nội địa (BR13)? |
| 9 | Theo dõi, sửa, hủy đơn | `OrdersController.cs`, `OrderService.EditAsync/CancelAsync` | Sửa đơn tính lại giá bằng gì (snapshot BR17)? |
| 10 | Bếp, shipper, phân công | `StaffController.cs`, `AdminOrdersController.cs` | Shipper chưa được phân công có giao được không (A-01)? |
| 11 | Báo cáo R1 | `Reports/RevenueReportService.cs` | R1 loại đơn nào? Chia doanh thu theo danh mục thế nào? |
| 12 | Dữ liệu mẫu 30 ngày | `Setup/OrderHistorySeeder.cs` | Vì sao Hub D1 hiện 92%? |
| 13 | Test E2E UC1 | `tests/SaigonBite.E2E/OrderFlowTests.cs` | E2E-05 kiểm tra điều gì? |
| 14 | **Change Request – ZaloPay** | `Payments/ZaloPayStrategy.cs` + commit diff | Sửa những file nào? Có sửa class thanh toán cũ không? |

**Nếu không kịp:** trước 5:00 sáng Khánh chưa push thì Minh sẽ chạy cùng script để kịp nộp. Khi đó các commit sẽ đứng tên Minh và Khánh mất phần commit của mình, nên Khánh cố làm trước nhé.

---

## 2. PayPal sandbox (FR36, Tier 4a) – bắt buộc

Code đã gọi API thật **PayPal Orders v2**. Chỉ cần khóa sandbox của nhóm. Khi chưa có khóa, ứng dụng dùng trang duyệt mô phỏng có ghi chữ "Simulated", và **không được tính là Tier 4**.

### 2.1 Tạo app sandbox (khoảng 5 phút, miễn phí)
1. Vào <https://developer.paypal.com>, đăng nhập bằng tài khoản PayPal (chưa có thì tạo mới, miễn phí).
2. **Apps & Credentials**, chọn tab **Sandbox**, bấm **Create App**:
   - App name: `SaigonBite G7`.
   - Type: **Merchant**.
   - Bấm Create.
3. Copy **Client ID** và **Secret**. **Không gửi khóa qua chat nhóm, không commit lên Git.**
4. **Testing Tools → Sandbox Accounts**. Trong danh sách có sẵn một tài khoản loại **Personal** (người mua). Bấm vào tài khoản đó để xem **email** và **password**; đây là tài khoản dùng để duyệt thanh toán khi test.

### 2.2 Nhập khóa vào máy demo (không lên Git)
```powershell
cd src\SaigonBite.Web
dotnet user-secrets set "PayPal:ClientId" "<Client ID>"
dotnet user-secrets set "PayPal:Secret"   "<Secret>"
cd ..\..
dotnet run --project src\SaigonBite.Web
```
Mở <http://localhost:5080> và thử luồng sau:
1. Đăng nhập khách du lịch `emma.wilson@example.com` / `Customer@2026`.
2. Chọn Hub TD, thêm 2 Poke cá hồi, 1 Salad gà nướng, 1 Nước cam tươi.
3. Ở checkout, nhập mã `WELCOME10`, chọn **PayPal**. Nhãn phải là **"Live sandbox · Tier 4"**.
4. Bấm Place order. Trình duyệt chuyển sang **sandbox.paypal.com**.
5. Đăng nhập tài khoản **Personal** ở bước 2.1, bấm **Pay**.
6. Quay về SaigonBite, trang báo **Payment confirmed** có **Capture ID** thật (không bắt đầu bằng `SIMCAP`).
7. Vào developer.paypal.com, mở **Sandbox Accounts**, chọn tài khoản **Business**, xem **Activity**: giao dịch xuất hiện ở đó.
8. Chụp màn hình bước 6 và 7, gửi Minh để đưa vào report (bằng chứng Tier 4a).
9. Thử hủy một đơn PayPal khi còn Placed: trang đơn ghi **Refunded**, và Activity trên sandbox có giao dịch hoàn tiền.

Muốn chạy test E2E với PayPal thật:
```powershell
$env:PAYPAL_BUYER_EMAIL="<email Personal>"; $env:PAYPAL_BUYER_PASSWORD="<password>"
powershell -ExecutionPolicy Bypass -File tests\run-e2e.ps1
```

---

## 3. Xác nhận Change Request

Thầy giao Change Request ở tuần 5. Nhóm đang làm theo **giả định "thêm phương thức thanh toán ZaloPay cho khách nội địa"**, là ví dụ đầu tiên đề đưa ra.

- **Nếu thầy giao đúng một phương thức thanh toán mới** (ZaloPay, ShopeePay, ví khác): báo tên phương thức cho Minh. Đổi tên chỉ là sửa 1 class.
- **Nếu thầy giao luật giá mới** (ví dụ phụ phí đêm khuya) hoặc yêu cầu khác: **chụp hoặc copy nguyên văn gửi Minh ngay**. Thiết kế đã sẵn chỗ: thêm một bước trong `PricingService` và test EP/BVA cho ngưỡng mới.

---

## 4. Deploy lên MonsterASP.NET (miễn phí, có SQL Server)

Hostinger gói thường không chạy được ASP.NET, chỉ gói VPS trả phí mới chạy được. Vercel và Cloudflare không chạy .NET. Nhóm dùng **MonsterASP.NET**: gói free hỗ trợ ASP.NET Core 8 và có MSSQL, không cần thẻ.

1. Đăng ký tại <https://www.monsterasp.net> và xác nhận email.
2. Trong control panel, vào **Websites → Create website**, chọn tên miền miễn phí, ví dụ `saigonbite-g7.runasp.net`. Nếu được hỏi phiên bản .NET thì chọn **.NET 8**.
3. Vào **Databases → Create MSSQL database**. Ghi lại **server, database, login, password**. Panel thường có sẵn một connection string mẫu để copy.
4. Trên máy, ở thư mục repo:
   ```powershell
   powershell -ExecutionPolicy Bypass -File tools\deploy\publish.ps1 `
     -ConnectionString "Server=<server>;Database=<db>;User Id=<login>;Password=<password>;TrustServerCertificate=True;MultipleActiveResultSets=True" `
     -PayPalClientId "<Client ID>" -PayPalSecret "<Secret>"
   ```
   Script tạo `publish\app\` và `publish\SaigonBite-publish.zip`. Khóa chỉ nằm trong `publish\app\web.config` trên máy và trên host, không lên Git.
5. Upload **nội dung** thư mục `publish\app` vào thư mục `wwwroot` của website. Dùng **File Manager** (upload file zip rồi giải nén) hoặc FTP (thông tin FTP có trong panel).
6. Mở link website. Lần đầu ứng dụng tự tạo bảng và nạp dữ liệu mẫu, mất khoảng 30–60 giây.
7. Thử đăng nhập admin `admin@saigonbite.vn` / `Admin@2026`, rồi **gửi link cho Minh** để ghi vào `readme.txt`.

Nếu lỗi 500.30: xem file `logs` trong panel, hoặc tạm sửa `stdoutLogEnabled="true"` trong `web.config` để xem log. Thường là sai connection string. Gửi Minh ảnh chụp lỗi.

---

## 5. Demo trực tiếp (Khánh chạy UC1, khoảng 5 phút)

Kịch bản demo chi tiết nằm trong file kịch bản nhóm gửi riêng. Đường đi chính:
1. **Khách nội địa** `0912345678` / `Customer@2026`:
   - Chọn Hub TD (bếp vắng, giảm 10%). Thấy Hub D1 đầy 92% bị khóa.
   - Thêm 2 phở, 1 gỏi cuốn, 1 bánh mì; tổng **205.000đ** nếu đặt ngoài giờ cao điểm (7:00 sáng là ngoài giờ).
   - Chọn COD, theo dõi đơn, sửa đơn (giá tính theo snapshot), hủy một đơn khác (hoàn tiền).
2. **Khách du lịch** `emma.wilson@example.com`: thấy MoMo và VNPay bị khóa, thanh toán **PayPal sandbox**.
3. **Bếp** `kitchen.td@saigonbite.vn` / `Staff@2026`:
   - Nhận đơn, nấu, báo sẵn sàng.
   - Admin phân công shipper; **shipper** `shipper.an@saigonbite.vn` xác nhận thu tiền rồi giao xong.
4. **Admin**: mở **R1 Revenue**.
5. Nói về Change Request: mở commit "Change Request: add ZaloPay…" trên GitHub để thầy thấy chỉ có 1 class mới và 1 dòng đăng ký.

## 6. Contribution Statement
Minh gửi file PDF một trang. In ra, cả hai cùng ký, chụp hoặc scan rồi gửi lại Minh trước 6:00.
