# Kịch bản demo Part 3 – SaigonBite (Team G7)

Buổi demo: 7:00 sáng 30/11/2026, 10–15 phút, mỗi người tự chạy use case của mình, chiếu cả hai báo cáo, mỗi người trả lời ít nhất một câu hỏi riêng.
Slide: `TeamG7_Part3_Presentation.pptx` (13 slide, lời nói đầy đủ nằm trong phần Notes của từng slide).

| Người | Phụ trách khi demo |
|---|---|
| Lê Xuân Khánh (524H0055) | UC1 Place and Manage Orders (CRUD), pricing BR1–BR14, PayPal sandbox – Tier 4 (a), máy trạng thái, R1, Change Request |
| Ngô Bình Minh (524H0169) | Tổng quan, UC2 Manage Hubs & Capacity (CRUD), dashboard – Tier 4 (b), R2, kiểm thử, bàn giao |

---

## 1. Chuẩn bị (tối 29/11 và 6:30 sáng 30/11)

1. **Chạy bản local là chính, Somee là dự phòng.** Bản local nhanh và không phụ thuộc mạng.
   ```powershell
   cd saigonbite-g7
   git pull; git checkout v1.0.0
   # làm mới dữ liệu demo (xoá DB cũ, app tự tạo lại khi khởi động)
   sqlcmd -S localhost -E -C -Q "IF DB_ID('SaigonBite') IS NOT NULL BEGIN ALTER DATABASE SaigonBite SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE SaigonBite; END"
   dotnet run --project src/SaigonBite.Web     # http://localhost:5080
   ```
   Lúc 7:00 không phải giờ cao điểm nên ví dụ đầu tiên ra đúng **205.000đ** (giờ cao điểm 11:00–13:00 và 17:30–19:30 sẽ cộng R).
2. **Mở sẵn các cửa sổ trình duyệt, mỗi vai một profile riêng** (Edge/Chrome → Thêm hồ sơ, hoặc dùng hai trình duyệt khác nhau). Các cửa sổ InPrivate trong cùng một phiên dùng chung cookie nên sẽ đăng xuất lẫn nhau:

   | Vai | Tài khoản (bản local) | Mật khẩu |
   |---|---|---|
   | Khách nội địa | 0912345678 | Customer@2026 |
   | Khách du lịch | emma.wilson@example.com | Customer@2026 |
   | Bếp Hub TD | kitchen.td@saigonbite.vn | Staff@2026 |
   | Shipper | shipper.an@saigonbite.vn | Staff@2026 |
   | Admin | admin@saigonbite.vn | Admin@2026 |

   Bản Somee dùng mật khẩu riêng do Khánh đặt (xem tin nhắn riêng / readme.txt nộp eLearning).
3. **VNPay Sandbox (Tier 4 a):** chạy trên bản Somee (host đã có key). Mở sẵn một tab Somee, bấm *Xem tài khoản demo* ở trang đăng nhập để lấy tài khoản khách nội địa. Thử trước một lần ở mạng của phòng demo; nếu trang VNPay không mở được thì dùng ảnh chụp lần thanh toán thành công.
   **PayPal:** nhóm không có key sandbox (không nhận được mã SMS). Nếu sau này có Client ID/Secret thì đặt trước:
   `dotnet user-secrets set "PayPal:ClientId" "<Client ID>" --project src/SaigonBite.Web` và
   `dotnet user-secrets set "PayPal:Secret" "<Secret>" --project src/SaigonBite.Web`. Không có key thì app dùng trang duyệt mô phỏng có ghi rõ – vẫn demo được, nói rõ với thầy.
4. Mở sẵn video `SaigonBite_Part3_Demo.mp4` để chiếu nếu máy hoặc mạng gặp sự cố.
5. Mở sẵn tab GitHub (trang commits và tab Actions xanh) và báo cáo PDF.

---

## 2. Thứ tự và thời gian

| Thời điểm | Slide | Ai | Nội dung |
|---|---|---|---|
| 0:00 | 1 | Khánh | Chào, giới thiệu nhóm, phân công |
| 0:25 | 2 | Minh | 3 lớp, các con số kiểm thử |
| 1:10 | 3 | Khánh | Thứ tự demo |
| 1:25 | 4 → trình duyệt | Khánh | **UC1 trực tiếp**: Create, Read, Update, Delete |
| 3:30 | 5 → trình duyệt | Khánh | **PayPal**, bếp, gán shipper, shipper giao COD |
| 4:50 | 6 | Khánh | Máy trạng thái, test chuyển sai |
| 5:30 | 7 → trình duyệt | Minh | **UC2 trực tiếp**: Create, Read, Update, Delete hub |
| 7:30 | 8 → trình duyệt | Minh | **Dashboard** Tier 4 (b) |
| 8:20 | 9 → trình duyệt | Khánh, Minh | **R1** (Khánh) và **R2** (Minh) |
| 9:20 | 10 | Khánh | Change Request ZaloPay |
| 10:05 | 11 | Minh | Kiểm thử, Playwright, CI |
| 11:05 | 12 | Minh | Bàn giao: tag, commit, deploy, báo cáo |
| 11:40 | 13 | Khánh | Kết, mời thầy hỏi |

---

## 3. Thao tác demo trực tiếp

### UC1 – Khánh (khách nội địa)
1. Đăng nhập `0912345678`. Trang **Chọn bếp**: chỉ Hub TD (tải 20 %, nhãn *Bếp vắng −10 %*), Hub D1 (92 %, *Đầy*, không mở được).
2. Mở **Hub TD** → thêm 2 × Phở bò tái, 1 × Gỏi cuốn tôm thịt, 1 × Bánh mì thịt nướng → **Thanh toán**.
3. Chỉ từng dòng giá: S 200.000 (BR1) → Bếp vắng −20.000 (BR7) → mã giảm giá 0 (BR9) → phí giao 3,2 km 25.000 (BR3) → cao điểm 0 (BR4) → mưa 0 (BR5) → **205.000đ** làm tròn một lần (BR11).
4. Chỉ Apple Pay, PayPal bị khoá (BR13). Chọn **Tiền mặt (COD)** → **Đặt đơn**. → *Create*.
5. Trang theo dõi: trạng thái *Đã đặt*, lịch sử, snapshot giá. → *Read*.
6. **Sửa món** → đổi số lượng → *Tính lại giá* → *Lưu thay đổi*. Nói: giá tính theo snapshot lúc đặt (BR17). → *Update*.
7. Đặt nhanh đơn thứ hai (2 × Cơm tấm) → **Huỷ đơn** → *Đã huỷ*. Nói: chỉ huỷ được khi Placed/Confirmed (BR16); đơn trả online thì hoàn tiền đủ. → *Delete*.

### VNPay Sandbox, PayPal, bếp, shipper – Khánh
0. **VNPay trên Somee:** đăng nhập tài khoản demo khách nội địa → Hub TD → vài món → Thanh toán → chọn **VNPay** → Đặt đơn → trang test của VNPay → thẻ nội địa, ngân hàng NCB, thẻ test `9704198526191432198`, tên `NGUYEN VAN A`, ngày `07/15`, OTP `123456` → quay về SaigonBite. Tải lại trang đơn: thanh toán **Đã thanh toán** kèm mã giao dịch VNPay. Nói: link có chữ ký HMAC-SHA512, trạng thái chỉ đổi khi IPN có chữ ký đúng (VP-01, VP-03). Chữ "mô phỏng" dưới VNPay ở checkout là nhãn cũ chưa đổi.
1. Cửa sổ admin (bản local): **bật Mưa lớn** trên dashboard.
2. Khách du lịch `emma.wilson@example.com`: Hub TD → 2 × Poke cá hồi, Salad gà nướng, Nước cam tươi (S = 320.000) → nhập **WELCOME10** → chỉ V = 28.800 (10 % của S − Q), phí giao 0 (BR6), mưa +10.000 → **269.000đ**.
3. Chọn **PayPal** → Đặt đơn → trang duyệt PayPal **mô phỏng** (có ghi rõ) → **Approve** → trang *Payment confirmed* có Capture ID. Nói: không mở được tài khoản PayPal sandbox vì không nhận được mã SMS, nên cổng thật của nhóm là VNPay.
4. Admin **tắt Mưa lớn**.
5. Bếp `kitchen.td`: đơn nội địa vừa đặt → **Confirm → Start cooking → Mark ready**. (Đơn PayPal chưa capture thì nút Confirm bị chặn – SM-05.)
6. Admin → **Shipper assignment** → chọn *Phạm Văn An* → **Assign**.
7. Shipper `shipper.an`: **Picked up** → **Confirm cash** → **Delivered** (không xác nhận tiền thì không Delivered được – BR14).

### UC2 – Minh (admin)
1. **Hubs & capacity**: chỉ cột sức chứa, đơn đang chạy, tải không làm tròn, dải màu. → *Read*.
2. **New hub**: mã `NB`, tên *Hub NB · Nhà Bè*, chọn 1 thương hiệu, sức chứa **0** → lỗi FR5; sửa thành **12** → lưu. → *Create*.
3. Sửa sức chứa 12 → 15 → lưu; nói luật Bếp vắng và chặn 90 % dùng ngay sức chứa mới. → *Update*.
4. **Deactivate hub** NB → thành *Inactive* nhưng vẫn trong danh sách (soft-delete). → *Delete*.
5. Mở **Hub D1** → **Deactivate** → bị từ chối A-07 vì còn đơn đang chạy.
6. **Dashboard**: đổi khoảng ngày, chọn một hub, chỉ tải trực tiếp cập nhật mỗi 15 giây.

### Hai báo cáo
- Khánh mở **Revenue (R1)**: theo nhóm thương hiệu và phương thức; đơn Cancelled/Failed bị loại; nút CSV.
- Minh mở **Hub utilization (R2)**: số đơn, thời gian chuẩn bị TB (Confirmed → Ready), tải, giảm giá Bếp vắng; Hub GV ngừng vẫn có.

---

## 4. Câu hỏi có thể gặp

**Khánh (UC1, pricing, payment)**
- *Vì sao làm tròn một lần ở cuối?* – BR11 yêu cầu; làm tròn giữa chừng làm sai lệch, ví dụ T-34 có V = 10.000,1 trước khi làm tròn.
- *Voucher tính trên gì?* – Trên S − Q (sau giảm Bếp vắng), có trần 30.000; FIXED không vượt quá S − Q (T-54).
- *COD 1.000.000 có được không?* – Được, biên là ≤ 1.000.000 (T-50); 1.001.000 thì không (T-51).
- *Thêm phương thức thanh toán mới thì sửa gì?* – Một class mới cài IPaymentStrategy và một dòng đăng ký DI; resolver không đổi (Change Request ZaloPay, CR-01…CR-04).
- *Vì sao bếp không xác nhận được đơn PayPal chưa capture hay đơn VNPay chưa có IPN?* – Tránh nấu đơn chưa thanh toán (FR36); guard trong OrderStateMachine (SM-05).
- *IPN của VNPay kiểm tra gì?* – Chữ ký HMAC-SHA512 trên toàn bộ tham số, mã merchant, mã đơn, số tiền; IPN lặp lại không đổi gì nữa (VP-01, VP-03). Trang Return chỉ đọc kết quả, không tự ghi Đã thanh toán.
- *Vì sao đổi từ PayPal sang VNPay?* – Không mở được tài khoản PayPal sandbox (không nhận mã SMS); VNPay đăng ký sandbox bằng email và là phương thức khách nội địa vẫn dùng (BR13). Thêm VNPay chỉ cần một strategy mới, resolver không đổi.
- *Chuyển trạng thái sai bị chặn ở đâu?* – Ở OrderStateMachine trong business layer, không phải ở giao diện; E2E-05 thử từ trang cũ và server từ chối.
- *Đặt đơn có rollback không?* – Có, đơn, dòng món, thanh toán, lịch sử nằm trong một transaction; thanh toán lỗi thì không còn gì (OS-02, NFR5).

**Minh (UC2, dashboard, R2)**
- *Tải 89,5 % hay 89,66 % thì sao?* – Vẫn nhận đơn, vì so sánh không làm tròn (A-06; T-29, PR-02). Từ 90 % trở lên mới chặn.
- *Tải tính thế nào?* – (Confirmed + Preparing) ÷ sức chứa; đơn Placed chưa tính (H-02).
- *Vì sao soft-delete?* – Hub còn nằm trong lịch sử đơn và R2; xoá cứng làm hỏng báo cáo (FR24). Còn đơn đang chạy thì không cho ngừng (A-07).
- *Dashboard có khớp R1, R2 không?* – Dashboard gọi chính service của R1 và R2; E2E-06, E2E-07 so sánh trên trình duyệt.
- *Vì sao bảng Customers riêng (TPT)?* – EF Core table-per-type ánh xạ mỗi lớp trong cây kế thừa; Customer chứa phần xác thực chung của hai loại khách (BR18, A-03).
- *EP/BVA là gì, ví dụ?* – Chia miền giá trị thành phân vùng hợp lệ/không hợp lệ và thử ngay trên biên cùng một bước hai bên: phí giao 2,00 km → 15.000, 2,01 km → 20.000 (T-07, T-08).
- *Playwright chạy thế nào?* – `tests/run-e2e.ps1` tạo DB riêng, chạy app với đồng hồ 15:00, 8 test trên Edge headless, lưu TRX, HTML, trace; GitHub Actions chạy lại mỗi lần push.

---

## 5. Sự cố và phương án dự phòng

| Sự cố | Cách xử lý |
|---|---|
| Somee chậm hoặc ngủ | Dùng bản local (đã mở sẵn) |
| Máy local lỗi | Mở bản Somee; nếu cũng lỗi thì chiếu video demo |
| Trang VNPay Sandbox không mở được ở mạng phòng demo | Chiếu ảnh chụp lần thanh toán thành công và chỉ code VnPaySandbox, VnPayController; nói rõ trạng thái chỉ đổi khi có IPN |
| PayPal | Luôn dùng trang mô phỏng có ghi rõ; nói lý do không có key sandbox |
| Dữ liệu đã bị thay đổi khi tập | Chạy lại lệnh xoá DB ở mục 1 rồi `dotnet run` |
| Đang giờ cao điểm (tổng không ra 205.000) | Giải thích R = 20 % của D theo BR4; ví dụ đúng ngoài giờ cao điểm |
