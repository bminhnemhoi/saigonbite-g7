# Kịch bản thuyết trình và demo Part 3 – SaigonBite (Team G7)

Buổi báo cáo: 7:00 sáng 30/11/2026, 10–15 phút, sau đó thầy hỏi riêng từng người.
Slide: `TeamG7_Part3_Presentation.pptx` (13 slide). Video: `SaigonBite_Part3_Demo.mp4` (6 phút 33 giây).

| Người | Phụ trách nói | Slide |
|---|---|---|
| **Lê Xuân Khánh (524H0055)** | UC1 Place and Manage Orders, giá và thanh toán BR1–BR17, Tier 4 (a) VNPay, máy trạng thái, R1, Change Request | 1, 3, 4, 5, 6, 9 (R1), 10, 13 |
| **Ngô Bình Minh (524H0169)** | Tổng quan kiến trúc và sơ đồ, UC2 Manage Hubs & Capacity, Tier 4 (b) dashboard, R2, kiểm thử, bàn giao | 2, 7, 8, 9 (R2), 11, 12 |

Tài liệu có 4 phần:
- **A.** Ý tưởng chung: cả hai đọc kỹ để trả lời thống nhất.
- **B.** Lời nói theo từng slide.
- **C.** Kịch bản demo theo video, và cách demo lại trên web đã deploy.
- **D.** Câu hỏi thầy có thể hỏi, kèm đáp án.

Lời nói viết theo văn nói, đọc thử thành tiếng vài lần cho quen, không đọc nguyên văn khi đứng trước thầy.

---

## A. Hiểu chung trước khi nói

### A.1 Hệ thống được phát triển theo những bước nào

1. **Part 1 – yêu cầu.** Từ đề, nhóm viết FR (FR1…FR37), NFR (NFR1…NFR7) và nhật ký điểm mơ hồ A-01…A-08. Ví dụ: A-06 so sánh tải không làm tròn, A-07 không cho ngừng hub còn đơn đang chạy.
2. **Part 2 – thiết kế.** Gồm đặc tả use case, sequence diagram, state diagram của Order, CRC, class diagram có Strategy pattern, ERD và Figma.
3. **Part 3 – cài đặt theo từng bước nhỏ**, bước nào cũng build, chạy `dotnet test` và mở trình duyệt kiểm tra rồi mới sang bước sau:
   1. solution và EF Core model;
   2. giao diện chung;
   3. tài khoản và dữ liệu demo;
   4. UC2: tải hub, danh sách hub, CRUD hub;
   5. catalogue, R2, dashboard;
   6. PricingService, máy trạng thái, các strategy thanh toán, mỗi phần kèm test;
   7. UC1: checkout, theo dõi, sửa, huỷ, bếp, shipper;
   8. R1 và test end-to-end;
   9. Change Request;
   10. sau bản release candidate: sửa làm tròn R1, làm lại giao diện hai hành trình khách hàng, cổng VNPay Sandbox, CI và deploy.
4. **Kiểm thử song song với code.** 60 ca của Team Workbook (T-01…T-60) và 15 ca chuyển trạng thái sai (S-01…S-15) được viết thành xUnit giữ nguyên ID. Playwright chạy 8 kịch bản trên trình duyệt thật. GitHub Actions chạy lại toàn bộ mỗi lần push.

### A.2 Năm quyết định thiết kế quan trọng (nói được "vì sao")

| Quyết định | Vì sao |
|---|---|
| **3 lớp: Web / Business / Data**, controller chỉ gọi service qua interface | Luật nghiệp vụ nằm một chỗ, test được mà không cần giao diện; NFR2 (dễ bảo trì) |
| **PricingService là nơi duy nhất tính giá** | BR10 bắt đúng thứ tự tính, BR11 làm tròn một lần ở cuối. Nếu tính rải rác ở controller hay view thì sai lệch và không test được biên |
| **Strategy pattern cho thanh toán** | BR13 chia phương thức theo loại khách. Thêm phương thức mới chỉ thêm một class và một dòng đăng ký DI. Change Request ZaloPay và VNPay Sandbox đã chứng minh điều này |
| **OrderStateMachine dạng bảng chuyển trạng thái** | BR15: mọi chuyển trạng thái do server quyết, có kiểm tra vai trò và điều kiện; giao diện không tự đổi trạng thái được |
| **Snapshot giá lúc đặt, soft-delete hub** | BR17: sửa đơn thì tính theo điều kiện lúc đặt. Hub ngừng hoạt động vẫn còn trong lịch sử đơn và R2 (FR24) |

### A.3 Các sơ đồ được vẽ thế nào

Cả nhóm thống nhất: sơ đồ vẽ đúng ký hiệu UML chuẩn, đen trắng, không trang trí, để in ra vẫn đọc được. Các sơ đồ được sinh từ script `tools/diagrams/part3_diagrams.py` bằng Graphviz, nên mỗi khi code đổi thì vẽ lại được ngay và sơ đồ luôn khớp với code.

| Sơ đồ | Ký hiệu | Đọc thế nào |
|---|---|---|
| **Components (Hình 3.1)** | UML component; 3 khung là 3 project | Đọc từ trên xuống: Web → Business → Data → SQL Server. Mũi tên nét đứt đi ra cổng thanh toán: chỉ strategy VNPay và PayPal gọi ra ngoài |
| **Strategy (Hình 3.3)** | UML class diagram. `«interface»`; mũi tên nét đứt đầu tam giác rỗng là *hiện thực interface*; hình thoi rỗng với nhãn `1..*` là resolver *giữ nhiều* strategy; mũi tên nét đứt đầu nhọn là *phụ thuộc* | `ZaloPayStrategy` nét đứt là phần Change Request. `VnPayCheckoutStrategy` dùng `VnPaySandbox` khi host có key, và dùng `VnPayStrategy` mô phỏng khi không có key |
| **ERD (Hình 3.4, 3.5)** | Bảng và khoá ngoại | **Không vẽ tay**: script đọc `INFORMATION_SCHEMA` và `sys.foreign_keys` từ chính database mà EF Core migration tạo ra, nên đúng 16 bảng, 18 khoá ngoại thật |
| **State diagram (slide 6)** | UML state machine từ Part 2 | 8 bước chuyển của mục C trong đề; mỗi mũi tên ghi vai trò được phép và điều kiện |
| **Deployment (Hình 3.6)** | UML deployment node (khối 3D) | Trình duyệt → web server (Somee/IIS) → SQL Server; trình duyệt chuyển sang trang VNPay; VNPay gọi IPN có chữ ký về server; server gọi API hoàn tiền |

---

## B. Lời nói theo từng slide (khoảng 12 phút)

### Slide 1 – Mở đầu · KHÁNH · 0:00 → 0:30
> Dạ em chào thầy. Nhóm G7 xin trình bày sản phẩm cuối của SaigonBite – hệ thống đặt món cho chuỗi bếp chỉ giao hàng ở TP.HCM. Em là Lê Xuân Khánh, phụ trách UC1 Place and Manage Orders, module tính giá và thanh toán, báo cáo R1 và cổng thanh toán VNPay Sandbox. Bạn Ngô Bình Minh phụ trách UC2 Manage Hubs and Capacity, báo cáo R2 và dashboard của Admin. Phần Playwright hai bạn làm chung. Ứng dụng đang chạy online ở địa chỉ trên slide, mã nguồn nộp là tag v1.0.0 trên GitHub.

### Slide 2 – Kiến trúc và kết quả · MINH · 0:30 → 1:40
> Dạ em là Minh. Em xin nói nhanh cách nhóm xây hệ thống.
>
> *[Chỉ sơ đồ từ trên xuống.]* Đây là sơ đồ component vẽ theo UML, đúng ba lớp đã thiết kế ở Part 2:
> - Lớp Web chỉ có controller và view.
> - Lớp Business giữ toàn bộ luật từ BR1 đến BR18: PricingService tính giá, OrderStateMachine quyết định chuyển trạng thái, các strategy thanh toán, rồi các service của UC1, UC2 và báo cáo.
> - Lớp Data là EF Core Code First trên SQL Server.
>
> Controller chỉ gọi service qua interface đăng ký trong DI, nên không có controller hay view nào tự tính giá hay tự đổi trạng thái đơn. Mũi tên nét đứt đi ra ngoài là cổng thanh toán: chỉ strategy VNPay và PayPal được gọi ra ngoài.
>
> Nhóm làm theo từng bước nhỏ: dựng model và migration trước, rồi UC2 vì UC1 cần biết tải của hub, rồi bộ tính giá kèm test biên, rồi UC1, cuối cùng là báo cáo, Playwright và deploy. Bước nào cũng chạy test rồi mới làm tiếp.
>
> *[Chỉ các con số.]* Kết quả trên bản cuối: 160 unit test đều đạt, trong đó 87 ca EP/BVA và 15 ca chuyển trạng thái sai; 8 bài Playwright đạt; 44 dòng RTM đều có kết luận Pass. Các con số này được sinh từ file kết quả test, không gõ tay.

### Slide 3 – Thứ tự demo · KHÁNH · 1:40 → 1:55
> Thứ tự demo như bảng: em chạy UC1 trước, sau đó phần cổng thanh toán và máy trạng thái; Minh chạy UC2 và dashboard; tiếp theo là hai báo cáo; cuối cùng là Change Request, kiểm thử và bàn giao.

### Slide 4 – UC1 Place and Manage Orders · KHÁNH · 1:55 → 4:00

**Hiểu use case trước khi nói**
- **Actor:** Local Customer hoặc Foreign Tourist, hai lớp con của Customer.
- **Mục tiêu:** đặt một đơn có giá đúng luật, theo dõi đơn, sửa khi còn sớm, huỷ khi còn được phép.
- **Điều kiện trước:** đã đăng nhập và chọn khu vực giao.
- **Điều kiện sau:** đơn được lưu cùng các dòng món, snapshot giá, thanh toán và dòng lịch sử đầu tiên; trạng thái là Placed.

**Lời nói** *(vừa nói vừa thao tác trên trình duyệt, xem mục C.2)*
> UC1 của em là Place and Manage Orders, có đủ bốn thao tác CRUD.
>
> **Create.** Em là khách nội địa, đăng nhập bằng số điện thoại, giao đến Landmark 81. Trang chọn bếp chỉ hiện các hub trong bán kính 8 km theo BR2, kèm khoảng cách và mức tải. Hub TD đang tải 20%, dưới 30% nên có nhãn Bếp vắng, giảm 10% tiền món theo BR7. Hub D1 tải 92%, từ 90% trở lên là đầy nên không cho đặt, theo BR8.
>
> Em thêm 2 phở bò, 1 gỏi cuốn, 1 bánh mì, tạm tính S là 200.000. Trang thanh toán hiện từng dòng giá đúng thứ tự BR10, mỗi dòng ghi mã luật:
> - Bếp vắng trừ 20.000.
> - Mã giảm giá bằng 0.
> - Phí giao 3,2 km là 15.000 cộng 5.000 nhân 2, tức 25.000, theo BR3.
> - Ngoài giờ cao điểm và không mưa nên hai phụ phí bằng 0.
> - Tổng 205.000, đúng ví dụ trong đề. Tổng chỉ làm tròn một lần ở cuối theo BR11.
>
> Apple Pay và PayPal bị khoá vì là phương thức của khách du lịch, theo BR13. Em chọn tiền mặt và đặt đơn. Phía server, OrderService.PlaceAsync kiểm tra lại tải hub vì trong lúc em chọn món có thể bếp đã đầy, rồi lưu đơn, dòng món, snapshot giá, thanh toán và lịch sử trong **một transaction**. Nếu thanh toán lỗi thì không còn gì được lưu (OS-02, NFR5).
>
> **Read.** Trang theo dõi hiện trạng thái Placed, lịch sử trạng thái và snapshot giá. Khách chỉ xem được đơn của mình, theo FR35.
>
> **Update.** Khi đơn còn Placed thì được sửa món. Giá tính lại theo snapshot lúc đặt, tức tải bếp và thời tiết lúc đặt, chứ không theo giờ hiện tại (BR17). Như vậy khách không bị tăng giá chỉ vì vừa sửa món lúc trời bắt đầu mưa.
>
> **Delete.** Em đặt nhanh một đơn thứ hai rồi huỷ. Chỉ huỷ được khi đơn còn Placed hoặc Confirmed (BR16); đơn đã trả online thì được hoàn tiền đủ (FR23). Đơn không bị xoá khỏi database mà chuyển sang Cancelled và giữ lịch sử.
>
> *[Quay lại slide, chỉ bảng.]* Bảng bên phải là đường đi của từng thao tác trong code: route, hàm nghiệp vụ và test tương ứng. Ví dụ Create là POST /checkout/place gọi OrderService.PlaceAsync, được kiểm bởi T-53, OS-01, OS-02 và E2E-01.

**Luồng thay thế** (nói nếu còn thời gian hoặc khi thầy hỏi):
- **A1:** hub vừa chạm 90% → đơn bị từ chối, không lưu gì (OS-01).
- **A2:** mã giảm giá hết hạn hoặc chưa đủ tối thiểu → vẫn tính giá nhưng bỏ mã, hiện lý do bằng ngôn ngữ của khách (BR9, M-02).
- **A3:** tiền món dưới 50.000 → từ chối (BR1, T-01).
- **A4:** thanh toán VNPay hoặc PayPal chưa có kết quả → bếp không xác nhận được (SM-05).
- **A5:** huỷ sau khi bếp đã nấu → server từ chối (BR16, E2E-05).

### Slide 5 – Tier 4 (a) cổng thanh toán · KHÁNH · 4:00 → 5:20
> Phần Tier 4 của em là cổng thanh toán thật. Nhóm dự định dùng PayPal sandbox, nhưng không mở được tài khoản developer vì mã xác thực SMS không về điện thoại. Vì vậy em chuyển sang **VNPay Sandbox** – phương thức khách nội địa vẫn dùng, đăng ký sandbox bằng email.
>
> *[Chỉ 4 ô luồng.]*
> 1. SaigonBite tạo link thanh toán gồm mã merchant, số tiền, mã đơn, thời hạn 15 phút, rồi ký bằng **HMAC-SHA512** với khoá bí mật.
> 2. Khách được chuyển sang trang test của VNPay và trả bằng thẻ test.
> 3. VNPay gọi **IPN** về SaigonBite. VnPayController kiểm chữ ký, mã merchant, số tiền và mã đơn. Sai một trong các điều kiện đó thì bỏ qua.
> 4. Chỉ khi IPN hợp lệ thì thanh toán mới là Đã thanh toán, và lúc đó bếp mới xác nhận được đơn.
>
> Trang return mà khách quay về chỉ để đọc kết quả, không tự ghi đã thanh toán, vì người dùng có thể sửa URL.
>
> Về thiết kế: em chỉ thêm class VnPayCheckoutStrategy cài IPaymentStrategy và thay một dòng đăng ký DI. Host có key thì gọi VNPay thật, không có key thì dùng bản mô phỏng có ghi rõ. Resolver và các strategy khác không đổi. Khoá bí mật chỉ nằm trong cấu hình của host, không có trong Git. Bốn test VP-01 đến VP-04 kiểm: IPN bị sửa số tiền phải bị từ chối, IPN chỉ được ghi nhận một lần, và hoàn tiền phân biệt "đã xong" với "đang xử lý".
>
> PayPal vẫn giữ code Orders v2 – tạo đơn, duyệt, capture, hoàn tiền – nhưng bước duyệt là trang mô phỏng có ghi rõ. Ví dụ khách du lịch:
> - Giỏ 320.000; Bếp vắng trừ 32.000.
> - Mã WELCOME10 giảm 10% của S trừ Q, tức 28.800, trần 30.000 (BR9).
> - Từ 300.000 được miễn phí giao (BR6).
> - Đang mưa nên cộng 10.000 (BR5).
> - Tổng 269.200, làm tròn một lần thành 269.000.

### Slide 6 – Máy trạng thái · KHÁNH · 5:20 → 6:00
> Mọi chuyển trạng thái đi qua OrderStateMachine ở lớp Business. Sơ đồ này là state diagram từ Part 2, có đúng 8 bước chuyển của mục C trong đề; mỗi bước quy định vai trò nào được làm và điều kiện gì. Ví dụ:
> - Chỉ bếp của đúng hub mới xác nhận được đơn.
> - Đơn COD chỉ được chuyển sang Delivered khi shipper đã xác nhận thu tiền, theo BR14.
>
> *[Chỉ ảnh E2E-05.]* Đây là test Playwright E2E-05: khách mở trang từ trước, trong lúc đó bếp đã chuyển đơn sang Preparing. Khách bấm Huỷ trên trang cũ thì server vẫn từ chối, vì kiểm tra nằm ở server chứ không phải ở nút bấm. Bảng bên dưới là một số trong 15 ca chuyển sai S-01 đến S-15. Ca nào cũng kiểm thêm là trạng thái và lịch sử không bị đổi.

### Slide 7 – UC2 Manage Hubs & Capacity · MINH · 6:00 → 8:00

**Hiểu use case trước khi nói**
- **Actor:** System Admin.
- **Mục tiêu:** quản lý danh sách hub và sức chứa bếp. Sức chứa quyết định tải, mà tải quyết định giá (BR7) và việc nhận đơn (BR8). Vì vậy UC2 là đầu vào của UC1.
- **Dữ liệu:** bảng Hubs, HubBrands, HubDistances.
- **Lớp xử lý:** HubService (CRUD), HubLoadService (tính tải).
- **Công thức tải:** (đơn Confirmed + Preparing) ÷ sức chứa. Đơn Placed chưa tính, vì bếp chưa nhận (H-02).

**Lời nói** *(vừa nói vừa thao tác, xem mục C.3)*
> Dạ đây là UC2 của em, Manage Hubs and Capacity, cũng đủ CRUD.
>
> **Read.** Trang Hubs and capacity liệt kê mọi hub: sức chứa, số đơn đang chạy, tải và dải màu Quiet dưới 30%, Normal, Full từ 90%. Tải được **so sánh không làm tròn**, đây là giả định A-06 nhóm đặt ở Part 1. Ví dụ 26 trên 29 đơn là 89,66%: nếu làm tròn thành 90% thì hub bị chặn oan, còn so sánh không làm tròn thì hub vẫn nhận đơn (PR-02).
>
> **Create.** Em tạo hub Nhà Bè và thử nhập sức chứa 0: server từ chối theo FR5, vì sức chứa phải là số nguyên dương; chia cho 0 cũng không tính được tải. Hub cần ít nhất một thương hiệu đang hoạt động và có khoảng cách tới các khu vực giao để áp BR2. Nhập 12 thì lưu được, và hub xuất hiện ngay cho khách trong bán kính 8 km.
>
> **Update.** Em đổi sức chứa 12 thành 15. Luật Bếp vắng và luật chặn 90% dùng ngay sức chứa mới, nên hạ sức chứa có thể đẩy hub sang Full (H-07).
>
> **Delete.** Ngừng hub là **xoá mềm**: hub không còn hiện cho khách nhưng vẫn nằm trong lịch sử đơn và trong báo cáo R2. Nếu xoá hẳn thì các đơn cũ và báo cáo sẽ hỏng (FR24). *[Mở Hub D1, bấm Deactivate.]* Hub D1 đang có đơn chạy nên bị từ chối theo A-07: không được ngừng bếp khi khách còn chờ món.
>
> *[Chỉ bảng trên slide.]* Mỗi thao tác có test riêng, H-01 đến H-09. E2E-08 chạy lại cả bốn thao tác trên trình duyệt thật.

### Slide 8 – Tier 4 (b) Dashboard · MINH · 8:00 → 8:50
> Dashboard của Admin là phần Tier 4 của em. Trên cùng là các chỉ số: số đơn, doanh thu, thời gian chuẩn bị trung bình, tỉ lệ đơn Bếp vắng. Bên dưới là doanh thu 14 ngày, tải từng hub tự cập nhật mỗi 15 giây qua một endpoint trả JSON, đơn theo trạng thái, tỉ lệ phương thức thanh toán và công tắc mưa lớn.
>
> Bộ lọc ngày và hub áp cho mọi biểu đồ. Điểm em chú ý nhất là **số trên dashboard phải khớp với R1 và R2**: DashboardService không tự tính lại mà gọi chính service của hai báo cáo. Hai test E2E-06 và E2E-07 so sánh số trên dashboard với số trên R1, R2 ngay trên trình duyệt.

### Slide 9 – Hai báo cáo · KHÁNH (R1) rồi MINH (R2) · 8:50 → 9:50
> **Khánh:** R1 là doanh thu theo nhóm thương hiệu và theo phương thức thanh toán. Đơn Cancelled và Failed bị loại. Một đơn có thể có món của ba nhóm, nên tổng tiền đơn được chia theo tỉ lệ tiền món. Lúc kiểm thử, em phát hiện làm tròn từng nhóm riêng có thể lệch 1 đồng so với tổng. Em sửa bằng cách làm tròn xuống rồi cộng phần đồng dư cho các nhóm có phần lẻ lớn nhất, nên hai bảng luôn cộng ra đúng một số doanh thu. Test R1-01 kiểm hai trường hợp lệch theo hai chiều. Báo cáo xuất được CSV.
>
> **Minh:** R2 tính theo từng hub: số đơn đã xử lý, thời gian chuẩn bị trung bình tính từ lịch sử trạng thái Confirmed đến Ready, tải hiện tại và tổng giảm giá Bếp vắng. Hub GV đã ngừng vẫn có trong báo cáo, nhờ xoá mềm ở UC2.

### Slide 10 – Change Request · KHÁNH · 9:50 → 10:35
> Change Request tuần 5 nhóm tự đặt theo ví dụ trong đề: thêm một phương thức thanh toán. Nhóm chọn ví ZaloPay cho khách nội địa.
>
> *[Chỉ sơ đồ.]* Trên sơ đồ class, ZaloPayStrategy là class nét đứt. Thay đổi gồm một class mới, một dòng đăng ký DI, một giá trị enum, nhãn và logo ở giao diện. Resolver không phải sửa, vì nó nhận mọi strategy đã đăng ký rồi lọc theo nhóm khách.
>
> *[Chỉ khung commit.]* Bằng chứng là commit ab3b4e3 có 7 file, trong đó không có file nào của MoMo, VNPay, COD, Apple Pay, PayPal hay resolver. Test CR-04 kiểm năm phương thức cũ vẫn chạy như trước. Sau này VNPay Sandbox cũng được thêm đúng theo cách đó.

### Slide 11 – Kiểm thử · MINH · 10:35 → 11:35
> Kiểm thử có ba tầng.
>
> **Unit test với xUnit: 160 ca**, mỗi ca có ID trong tên test, giữ nguyên ID T-01 đến T-60 của Team Workbook. Service cần database thì chạy trên SQLite in-memory cho nhanh.
>
> **EP và BVA:** mỗi ngưỡng số của BR1 đến BR12 và BR14 được chia thành vùng hợp lệ và vùng không hợp lệ, rồi thử ngay trên biên và lệch một bước về hai bên. Bước là đơn vị nhỏ nhất mà luật nhìn thấy: 1 đồng cho tiền món, 0,01 km cho khoảng cách, 1 phút cho giờ cao điểm. *[Chỉ bảng BR3.]* Ví dụ 2,00 km phí là 15.000, 2,01 km thành 20.000; 8,00 km là 51.000, quá 8 km thì không giao. Tổng cộng 87 ca EP/BVA, đề yêu cầu tối thiểu 20.
>
> **Playwright** là phần Tier 4 làm chung: 8 kịch bản chạy trên Edge thật, có trace và ảnh chụp. Script tạo database riêng và đặt đồng hồ lúc 15:00 để ví dụ ra đúng 205.000 bất kể giờ chạy. GitHub Actions chạy lại build và toàn bộ test mỗi lần push.
>
> Cột Pass/Fail trong báo cáo được sinh từ file kết quả TRX, không gõ tay.

### Slide 12 – Bàn giao · MINH · 11:35 → 12:10
> Mã nguồn nộp là **tag v1.0.0** trên GitHub, cũng là commit đang chạy trên Somee; bản zip của tag nộp kèm để dự phòng.
>
> Số commit trên slide đếm theo tác giả trong Git. Các commit UC1 do em chuẩn bị thành bản vá; Khánh chạy test rồi đưa lên main, nên Git ghi em là tác giả và Khánh là người commit. Phần sau đó – VNPay, sửa R1, giao diện, CI, deploy – Khánh tự viết và commit. Mục 3.1 của báo cáo ghi rõ điều này.
>
> App deploy trên Somee; vì hosting miễn phí có thể ngủ hoặc hết hạn, nhóm nộp kèm video. Báo cáo Part 3 có đủ so sánh thiết kế với Part 2, Change Request Impact Note, test plan, EP/BVA, test chuyển trạng thái sai, bằng chứng, RTM và deploy.

### Slide 13 – Kết · KHÁNH · 12:10 → 12:30
> Dạ phần trình bày của nhóm em đến đây là hết. Em và Minh sẵn sàng trả lời câu hỏi của thầy về use case của từng người. Em cảm ơn thầy.

---

## C. Demo

### C.1 Chuẩn bị (6:00–6:45)

**Hai máy, mỗi vai một profile trình duyệt riêng.** Edge hoặc Chrome → *Thêm hồ sơ*. Cửa sổ InPrivate trong cùng một phiên dùng chung cookie nên sẽ đăng xuất lẫn nhau.

**Bản local là chính.** Chạy nhanh, không phụ thuộc mạng, và dữ liệu sạch để ra đúng 205.000:
```powershell
cd saigonbite-g7
git checkout v1.0.0
sqlcmd -S localhost -E -C -Q "IF DB_ID('SaigonBite') IS NOT NULL BEGIN ALTER DATABASE SaigonBite SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE SaigonBite; END"
dotnet run --project src/SaigonBite.Web        # http://localhost:5080
```

| Vai | Tài khoản (bản local) | Mật khẩu |
|---|---|---|
| Khách nội địa | 0912345678 | Customer@2026 |
| Khách du lịch | emma.wilson@example.com | Customer@2026 |
| Bếp Hub TD | kitchen.td@saigonbite.vn | Staff@2026 |
| Shipper | shipper.an@saigonbite.vn | Staff@2026 |
| Admin | admin@saigonbite.vn | Admin@2026 |

Mở sẵn thêm 3 tab:
- Somee: https://saigonbite-g7.somee.com/ (mở trước vài phút để host thức dậy);
- video `SaigonBite_Part3_Demo.mp4`;
- báo cáo PDF.

Lúc 7:00 không phải giờ cao điểm (11:00–13:00 và 17:30–19:30), nên ví dụ ra đúng 205.000.

### C.2 Demo UC1 theo video – KHÁNH

Mốc thời gian là vị trí tương ứng trong video. Nếu demo trực tiếp lỗi, mở video đúng mốc đó và nói theo phụ đề.

| Video | Thao tác | Lời giải thích ngắn |
|---|---|---|
| 0:00–0:07 | Thẻ mở đầu, thẻ UC1 | – |
| 0:07 | Đăng nhập 0912345678 | Khách nội địa đăng nhập bằng số điện thoại Việt Nam (BR18) |
| ~0:15 | Trang **Chọn bếp** gần Landmark 81 | Khoảng cách và tải từng hub; Hub TD 20% có giảm 10% (BR7); Hub D1 92% không mở được (BR8) |
| ~0:25 | Mở Hub TD, thêm 2 phở bò tái, 1 gỏi cuốn, 1 bánh mì thịt nướng | S = 200.000 |
| ~0:35 | **Thanh toán** | Đọc từng dòng: Bếp vắng −20.000 · phí giao 3,2 km 25.000 · tổng **205.000** (BR10, BR11). Apple Pay, PayPal bị khoá (BR13) |
| ~0:50 | Chọn **Tiền mặt (COD)** → Đặt đơn | **Create** xong, trạng thái Placed |
| ~0:55 | Trang đơn | **Read**: lịch sử trạng thái, snapshot giá |
| ~1:05 | **Sửa món** → đổi số lượng → Tính lại giá → Lưu | **Update**: giá tính theo snapshot lúc đặt (BR17) |
| ~1:25 | Đặt đơn thứ hai → **Huỷ đơn** | **Delete**: chỉ huỷ khi Placed hoặc Confirmed (BR16); đơn chuyển Cancelled, giữ lịch sử |
| ~1:45 | Cửa sổ admin: **bật Mưa lớn** trên dashboard | Đơn mới cộng 10.000 (BR5) |
| 1:52 | Thẻ Tier 4 (a) | – |
| ~1:55 | Đăng nhập emma.wilson@example.com | Khách du lịch đăng ký bằng hộ chiếu và quốc tịch (BR18) |
| ~2:05 | Hub TD: 2 poke cá hồi, salad gà nướng, nước cam | S = 320.000 |
| ~2:20 | Nhập **WELCOME10** → Áp dụng | V = 10% của (S − Q) = 28.800 (BR9) |
| ~2:30 | Xem tổng | Miễn phí giao từ 300.000 (BR6) · mưa +10.000 · làm tròn một lần → **269.000** |
| ~2:40 | Chọn **PayPal** → Đặt đơn → trang duyệt mô phỏng → **Approve** | Trang mô phỏng có ghi rõ; quay về thì đơn có capture ID (FR36) |
| ~3:05 | Admin **tắt Mưa lớn** | – |
| 3:11 | Thẻ "Kitchen, shipper and the order state machine" | – |
| ~3:15 | Đăng nhập kitchen.td: đơn COD → **Confirm → Start cooking → Mark ready** | Mỗi bước thêm một dòng lịch sử (NFR6); chỉ bếp của Hub TD làm được |
| ~3:45 | Admin → **Shipper assignment** → chọn *Phạm Văn An* → **Assign** | Gán shipper đang rảnh (A-01) |
| ~4:00 | Đăng nhập shipper.an: **Picked up** → **Confirm cash** → **Delivered** | Ready → Out for Delivery; COD phải xác nhận thu tiền mới được Delivered (BR14) |
| ~4:25 | Khách nội địa mở lại đơn | Delivered, thanh toán Paid, đủ lịch sử |

### C.3 Demo UC2, dashboard và báo cáo theo video – MINH (R1 do Khánh)

| Video | Thao tác | Lời giải thích ngắn |
|---|---|---|
| 4:40 | Thẻ UC2 | – |
| ~4:45 | Admin → **Hubs & capacity** | **Read**: sức chứa, đơn đang chạy, tải không làm tròn (A-06), dải màu |
| ~4:55 | **New hub** → mã `NB`, tên *Hub NB · Nhà Bè*, chọn thương hiệu, sức chứa **0** → Save | Bị từ chối theo FR5 |
| ~5:10 | Sửa sức chứa thành **12** → Save | **Create** xong; hub hiện cho khách trong bán kính 8 km |
| ~5:20 | Sửa sức chứa 12 → **15** | **Update**: luật BR7, BR8 dùng sức chứa mới ngay |
| ~5:30 | **Deactivate** hub NB | **Delete** = xoá mềm; hub vẫn trong lịch sử và R2 (FR24) |
| ~5:40 | Mở **Hub D1** → Deactivate | Bị từ chối vì còn đơn đang chạy (A-07) |
| 5:51 | Thẻ "Tier 4 (b) dashboard and the two reports" | – |
| ~5:55 | **Dashboard** | KPI, doanh thu 14 ngày, tải hub cập nhật mỗi 15 giây, công tắc mưa (FR37) |
| ~6:05 | **Revenue (R1)** – *Khánh nói* | Theo nhóm thương hiệu và phương thức; loại Cancelled, Failed (FR25) |
| ~6:15 | **Hub utilization (R2)** | Số đơn, thời gian chuẩn bị, tải, giảm giá Bếp vắng; Hub GV ngừng vẫn có (FR26) |
| 6:29 | Màn kết | 160/160 unit test · 8/8 Playwright |

### C.4 Demo lại trên web đã deploy (Somee)

Địa chỉ: **https://saigonbite-g7.somee.com/**. Somee là hosting miễn phí nên lần mở đầu có thể mất 10–20 giây, và trang có banner quảng cáo của Somee. Dữ liệu trên Somee dùng chung và giữ lại qua các lần thử, giờ là giờ thật. Vì vậy tổng tiền có thể khác 205.000 nếu tải bếp đã thay đổi hoặc đang giờ cao điểm.

**1. Tài khoản**
- Trang **Đăng nhập** → bấm **Xem tài khoản demo**: hiện hai tài khoản khách công khai (khách nội địa `demo-local@…`, khách du lịch `demo-tourist@…`) kèm mật khẩu.
- Admin, bếp, shipper trên Somee dùng mật khẩu riêng do Khánh đặt. Khánh tự đăng nhập các vai này; nếu không có mật khẩu thì làm các vai này trên bản local.

**2. Khách nội địa trả bằng VNPay Sandbox – KHÁNH** *(đây là phần Tier 4 (a) chạy thật)*
1. Đăng nhập tài khoản demo khách nội địa → chọn khu vực **Landmark 81** → **Hub TD** → thêm vài món (tối thiểu 50.000) → **Thanh toán**.
2. Chọn **VNPay** → **Đặt đơn**. Trình duyệt chuyển sang trang test của VNPay.
   - Dưới chữ VNPay ở trang checkout vẫn hiện "Thanh toán ngay (mô phỏng)". Đây là nhãn cũ chưa đổi; host đang có key nên luồng là sandbox thật.
3. Ở trang VNPay chọn **Thẻ nội địa và tài khoản ngân hàng** → ngân hàng **NCB** → nhập:
   - Số thẻ: `9704198526191432198`
   - Tên chủ thẻ: `NGUYEN VAN A`
   - Ngày phát hành: `07/15`
   - Bấm Tiếp tục → đồng ý điều khoản → OTP: `123456` → Thanh toán.
4. VNPay chuyển về SaigonBite. Nếu trang đơn còn ghi *"Chờ VNPay xác nhận"* thì đợi vài giây rồi tải lại: IPN đến thì trạng thái thành **Đã thanh toán**, kèm mã giao dịch VNPay.
5. Nói: "Trạng thái chỉ đổi khi VNPay gọi IPN có chữ ký đúng, kiểm cả số tiền và mã đơn; trang return không tự ghi đã thanh toán."
6. Nếu mạng phòng demo không vào được trang VNPay (máy nhóm từng bị timeout ở một số mạng), chiếu ảnh chụp lần thanh toán thành công và mở code `VnPaySandbox.cs`, `VnPayController.cs` để giải thích.

**3. Khách du lịch trả bằng PayPal (mô phỏng) – KHÁNH**
Đăng nhập tài khoản demo khách du lịch → Hub TD → thêm món → nhập WELCOME10 → chọn **PayPal** → Đặt đơn → trang duyệt mô phỏng → **Approve** → đơn có capture ID.

**4. Bếp, shipper, admin trên Somee – KHÁNH (nếu có mật khẩu)**
Các bước giống mục C.2 từ mốc ~3:15: bếp xác nhận → nấu → sẵn sàng; admin gán shipper; shipper lấy hàng → xác nhận thu tiền → giao xong.

**5. UC2, dashboard, R2 – MINH**
Với mật khẩu admin của Somee, các bước giống mục C.3. Lưu ý:
- Nếu đã tạo hub NB ở lần thử trước thì đổi sang mã khác, ví dụ `NB2`.
- Đừng ngừng các hub thật (BT, D1, Q7, TD) trên Somee, để buổi demo sau vẫn còn đủ dữ liệu.

### C.5 Sự cố thường gặp

| Sự cố | Cách xử lý |
|---|---|
| Somee chậm hoặc ngủ | Dùng bản local đã mở sẵn |
| Máy local lỗi | Chuyển sang Somee; nếu cũng lỗi thì chiếu video đúng mốc ở bảng C.2, C.3 và nói theo |
| Trang VNPay không mở được | Chiếu ảnh thanh toán thành công, giải thích luồng ký và IPN bằng code |
| Tổng không ra 205.000 | Kiểm tra giờ cao điểm (R1 = 20% phí giao theo BR4) hoặc tải Hub TD đã ≥ 30% (mất Bếp vắng); giải thích bằng luật tương ứng |
| Bị đăng xuất khi đổi vai | Dùng profile trình duyệt riêng cho từng vai |

---

## D. Câu hỏi thầy có thể hỏi

### Khánh – UC1, giá, thanh toán
- **Vì sao làm tròn một lần ở cuối?** BR11 yêu cầu vậy; làm tròn từng bước sẽ cộng dồn sai lệch. Ví dụ T-34 có V = 10.000,1 trước khi làm tròn, nên các bước giữ hai chữ số thập phân.
- **Voucher tính trên gì?** Trên S − Q (sau giảm Bếp vắng), PERCENT có trần tối đa; FIXED không vượt quá S − Q (T-54). Mỗi đơn tối đa một mã.
- **Giá tính ở đâu, theo thứ tự nào?** `PricingService.Quote`: S → Q → V → D → R1 cao điểm → R2 mưa → tổng → làm tròn (BR10). Mỗi ngưỡng là một hàm riêng nên test biên trực tiếp được.
- **Đặt đơn có rollback không?** Có: đơn, dòng món, snapshot, thanh toán, lịch sử nằm trong một transaction; thanh toán lỗi thì không còn dòng nào (OS-02, NFR5).
- **COD 1.000.000 có được không?** Được, biên là ≤ 1.000.000 (T-50); 1.001.000 thì không (T-51). Sửa đơn làm vượt 1.000.000 thì phải đổi phương thức (A-08, OS-04).
- **IPN VNPay kiểm gì? Vì sao không tin trang return?** Kiểm chữ ký HMAC-SHA512 trên toàn bộ tham số, mã merchant, mã đơn, số tiền; IPN lặp lại không đổi gì nữa (VP-01, VP-03). Trang return đi qua trình duyệt nên người dùng sửa được URL; IPN là VNPay gọi thẳng server.
- **Thêm phương thức thanh toán mới thì sửa gì?** Một class cài IPaymentStrategy, một dòng DI, một giá trị enum, nhãn và logo; resolver không đổi (ZaloPay, CR-01…CR-04).
- **Chuyển trạng thái sai bị chặn ở đâu?** Ở OrderStateMachine trong lớp Business; E2E-05 thử từ trang cũ và server vẫn từ chối.
- **Commit UC1 sao ghi tên Minh?** Các bản vá UC1 do Minh chuẩn bị; em đọc, chạy test và đưa lên main, nên Git ghi Minh là tác giả, em là người commit. Phần sau – sửa R1, VNPay, giao diện, CI, deploy – em tự viết và commit. Báo cáo mục 3.1 ghi rõ.

### Minh – UC2, dashboard, R2, kiểm thử
- **Tải 89,66% thì sao?** Vẫn nhận đơn, vì so sánh không làm tròn (A-06, PR-02). Từ 90% trở lên mới chặn (BR8).
- **Tải tính thế nào, vì sao không tính Placed?** (Confirmed + Preparing) ÷ sức chứa; đơn Placed bếp chưa nhận nên chưa chiếm bếp (H-02).
- **Vì sao xoá mềm?** Hub nằm trong lịch sử đơn và R2; xoá cứng sẽ hỏng khoá ngoại và báo cáo (FR24). Còn đơn đang chạy thì không cho ngừng (A-07).
- **Dashboard có khớp R1, R2 không?** DashboardService gọi chính service của R1, R2; E2E-06, E2E-07 so sánh trên trình duyệt.
- **Vì sao Customer có bảng riêng (TPT)?** EF Core table-per-type ánh xạ mỗi lớp trong cây kế thừa; Customer giữ phần xác thực chung của hai loại khách (BR18, A-03). Đề yêu cầu một schema chung cho hai loại khách.
- **EP/BVA là gì, cho ví dụ?** Chia miền giá trị thành phân vùng hợp lệ và không hợp lệ, thử trên biên và lệch một bước: 2,00 km → 15.000, 2,01 km → 20.000 (T-07, T-08).
- **ERD vẽ thế nào?** Script đọc INFORMATION_SCHEMA và sys.foreign_keys từ database thật do EF Core migration tạo, nên đúng 16 bảng, 18 khoá ngoại.
- **Playwright chạy thế nào?** `tests/run-e2e.ps1` tạo database riêng, chạy app với đồng hồ 15:00, chạy 8 test trên Edge headless, lưu TRX, HTML, trace; GitHub Actions chạy lại mỗi lần push.

### Câu hỏi chung
- **Nhóm có dùng AI không?** Có, và đã khai trong Appendix (Generative AI Usage Log): Claude Code hỗ trợ sinh code theo thiết kế Part 2, viết test từ Team Workbook, soạn nháp báo cáo, sơ đồ, slide, video; ChatGPT ImageGen vẽ một số ảnh minh hoạ. Nhóm giữ cấu trúc thiết kế của mình, kiểm tra mọi kết quả bằng 160 unit test, 8 Playwright và 4 kiểm tra trên trình duyệt, và tự sửa các lỗi test tìm ra. *(Trả lời thật; điểm quan trọng là giải thích được code của mình.)*
- **Change Request thầy giao là gì?** Nhóm tự đặt theo ví dụ trong đề là thêm một phương thức thanh toán, và báo cáo ghi rõ điều này.
- **Vì sao không dùng PayPal sandbox thật?** Không mở được tài khoản developer vì không nhận được mã SMS; nhóm chuyển sang VNPay Sandbox, code PayPal vẫn giữ và có test.
