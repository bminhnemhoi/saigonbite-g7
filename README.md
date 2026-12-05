<p align="center"><img src="design/brand/logo-horizontal.png" alt="SaigonBite" width="420"></p>

# SaigonBite – đặt món từ hệ thống bếp giao hàng

[![Kiểm thử Part 3](https://github.com/bminhnemhoi/saigonbite-g7/actions/workflows/part3.yml/badge.svg)](https://github.com/bminhnemhoi/saigonbite-g7/actions/workflows/part3.yml)
[![Bản nộp Part 3](https://img.shields.io/badge/Part%203-v1.1.0-blue)](https://github.com/bminhnemhoi/saigonbite-g7/releases/tag/v1.1.0)

Nhóm G7 · Nhập môn Công nghệ phần mềm · Học kỳ 1 năm học 2026–2027 · Trường Đại học Tôn Đức Thắng

Giảng viên Phạm Thái Kỳ Trung · **Mục tiêu Tier 4**

SaigonBite là hệ thống đặt món từ các bếp chuyên giao hàng tại TP.HCM. Khách nội địa đăng nhập bằng số điện thoại
Việt Nam và có thể chọn COD, MoMo, VNPay hoặc ZaloPay. Khách du lịch đăng ký bằng hộ chiếu và email, đăng nhập
bằng email và có thể chọn Apple Pay, PayPal hoặc COD. Bếp ít đơn giảm 10%, bếp có tải từ 90% tạm ngừng nhận
đơn mới và hệ thống tính giá theo thứ tự quy định ở BR10. Nhân viên bếp, shipper và quản trị có trang riêng.

- **Chạy trực tiếp trên máy:** [Hướng dẫn Windows](#quick-start) · [macOS và Linux](#step-by-step-setup)
- **Demo online:** [SaigonBite trên Azure](https://saigonbite-g7.azurewebsites.net/demo)
- **Bản nộp Part 3:** [Release v1.1.0](https://github.com/bminhnemhoi/saigonbite-g7/releases/tag/v1.1.0) là mốc mã nguồn của bộ nộp Final.

[![Trang chủ SaigonBite](docs/final/media/landing.jpg)](https://saigonbite-g7.azurewebsites.net/demo)

### Chấm thử trong một đơn hàng

1. Mở **Dùng thử → Khách nội địa**, chọn **Bếp Thủ Đức** và đặt một đơn COD.
2. Ngay trên đơn, lần lượt mở **Bếp → Phân công shipper → Shipper**. Trở lại màn hình khách để xem trạng thái **Đã giao**.
3. Trở lại **Dùng thử** để đặt đơn khách du lịch, mở **Bếp & sức chứa** hoặc lọc hai báo cáo quản trị.

<details>
<summary>Xem thao tác đặt đơn và giao diện hai báo cáo</summary>

![Thao tác đặt món](docs/final/media/commande.gif)

| R1 · Doanh thu | R2 · Hiệu suất bếp |
|---|---|
| ![Doanh thu](docs/final/media/r1.jpg) | ![Số đơn và thời gian xử lý](docs/final/media/r2.jpg) |

</details>

**Thanh toán khi chấm.** Azure dùng VNPay mô phỏng. Mục 3.4.5 trong báo cáo ghi giao dịch Sandbox thực và IPN có chữ ký ở lần triển khai trước. Nhóm chưa xác minh hoàn tiền đầu cuối qua nhà cung cấp.

## Mục lục

1. [Thành viên và ca sử dụng](#team-and-use-cases)
2. [Công nghệ](#technology)
3. [Chạy website trên Windows](#quick-start)
4. [Dùng SQL Server khác, macOS hoặc Linux](#step-by-step-setup)
5. [Tài khoản và luồng demo](#accounts-and-pages-to-try)
6. [Cấu hình](#configuration)
7. [Cổng thanh toán](#payment-gateways)
8. [Chạy kiểm thử](#running-the-tests)
9. [Triển khai](#deployment)
10. [Xử lý lỗi thường gặp](#troubleshooting)
11. [Cấu trúc thư mục](#repository-layout)
12. [Tài liệu](#documents)

<a name="team-and-use-cases"></a>

## Thành viên và ca sử dụng

| Ca sử dụng | Phụ trách | Phạm vi |
|---|---|---|
| **UC1 Đặt và quản lý đơn hàng** | Lê Xuân Khánh (524H0055) | Đặt, theo dõi, sửa và hủy đơn. Tính giá và thanh toán (BR1–BR14), quản lý giao hàng, báo cáo doanh thu R1, VNPay Sandbox (Tier 4a), yêu cầu thay đổi tích hợp ZaloPay, GitHub Actions và triển khai Azure. |
| **UC2 Quản lý bếp và công suất** | Ngô Bình Minh (524H0169) | Thêm, xem, sửa và ngừng hoạt động bếp, theo dõi tải, báo cáo hiệu suất bếp R2, quản lý tài khoản, thực đơn, mã giảm giá, cài đặt mưa lớn và bảng điều khiển quản trị (Tier 4b). |
| **Kiểm thử đầu cuối với Playwright (Tier 4c)** | Cả hai thành viên | Đơn của khách nội địa và khách du lịch, chuyển trạng thái ở bếp và khi giao, chặn chuyển trạng thái sai, báo cáo R1 và R2. |

<a name="technology"></a>

## Công nghệ

| Thành phần | Công nghệ sử dụng |
|---|---|
| Web | ASP.NET Core MVC (.NET 8), Razor, Bootstrap 5.3, Chart.js, xác thực bằng cookie có phân quyền, giao diện tiếng Việt và tiếng Anh |
| Nghiệp vụ | `SaigonBite.Business` chứa `PricingService` (BR1–BR12), `OrderStateMachine`, các phương thức thanh toán và `PaymentStrategyResolver` (BR13, BR14) |
| Dữ liệu | Entity Framework Core 8 Code First, SQL Server (2019, 2022, Express hoặc LocalDB) |
| Thanh toán | Tích hợp VNPay Sandbox và PayPal Orders v2, có chế độ mô phỏng để demo |
| Kiểm thử | xUnit (160 kiểm thử đơn vị), Playwright cho .NET (11 kiểm thử đầu cuối), GitHub Actions |
| Triển khai | Azure App Service và Azure SQL Database |

Mã nguồn chia thành ba dự án tương ứng với ba tầng. Controller tiếp nhận yêu cầu và gọi dịch vụ. Logic nghiệp vụ
nằm trong `SaigonBite.Business`. Xem sơ đồ và mô tả từng tầng trong [src/README.md](src/README.md).

<a name="quick-start"></a>

## Chạy website trên Windows

### 1. Cài công cụ

| Công cụ | Cách kiểm tra trong PowerShell |
|---|---|
| [Git for Windows](https://git-scm.com/install/windows) | `git --version` |
| [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) | `dotnet --list-sdks` có dòng bắt đầu bằng `8.0` |
| [SQL Server Express LocalDB](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb#installation-media) | `sqllocaldb info` |

Với SQL Server 2022 Express, chọn **Download Media → LocalDB** rồi chạy `SqlLocalDB.msi`. Nếu đã có Visual Studio,
có thể cài thành phần **SQL Server Express LocalDB** trong Visual Studio Installer. Mở lại PowerShell sau khi cài.
Khi chạy tay, chỉ cần ba công cụ trong bảng và trình duyệt.

### 2. Clone và chạy

Mở **PowerShell**, đứng ở thư mục muốn lưu repo, rồi chạy các lệnh sau trong cùng cửa sổ.

```powershell
git clone --branch v1.1.0 https://github.com/bminhnemhoi/saigonbite-g7.git
cd saigonbite-g7
$env:Grading__Enabled = 'true'
$env:Grading__PublicRoles = 'true'
$env:Grading__EndsUtc = [DateTimeOffset]::UtcNow.AddDays(1).ToString('o')
sqllocaldb start MSSQLLocalDB
$env:ConnectionStrings__SaigonBite = 'Server=(localdb)\MSSQLLocalDB;Database=SaigonBite_Local;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True'
dotnet run --project src/SaigonBite.Web
```

- Nếu LocalDB báo chưa có instance `MSSQLLocalDB`, chạy `sqllocaldb create MSSQLLocalDB`, rồi chạy lại từ dòng `sqllocaldb start MSSQLLocalDB`.
- Lần đầu, `dotnet run` tải các gói NuGet, build dự án, tạo database `SaigonBite_Local` và nạp dữ liệu mẫu. Ứng dụng tự áp dụng migration, seed bếp, menu, tài khoản và đơn mẫu cho hai báo cáo.
- Khi PowerShell hiện **Now listening on: http://localhost:5080**, mở [trang đổi vai local](http://localhost:5080/demo) hoặc [trang đăng nhập local](http://localhost:5080/account/login). Giữ cửa sổ PowerShell mở trong lúc sử dụng.
- Nếu cổng 5080 đang bận, chạy `dotnet run --project src/SaigonBite.Web -- --urls http://localhost:5081` và truy cập [cổng 5081](http://localhost:5081/).
- **Dừng server** bằng **Ctrl+C**. Lần chạy tiếp theo, dùng lại cùng chuỗi kết nối để giữ đơn đã tạo. Muốn thử với dữ liệu mẫu mới, đổi `Database=SaigonBite_Local` thành tên mới, chẳng hạn `Database=SaigonBite_Local_2`, rồi chạy lại.

Lệnh clone mở đúng tag của bộ nộp. Ba biến Grading bật đổi vai trên database mẫu trong 24 giờ. Khi mở PowerShell mới, đặt lại các biến rồi chạy ứng dụng.

<a name="step-by-step-setup"></a>

## Dùng SQL Server khác, macOS hoặc Linux

**Windows có sẵn SQL Server:** thay phần `Server=` trong lệnh PowerShell bằng `Server=localhost\SQLEXPRESS` nếu
dùng instance Express tên `SQLEXPRESS`, hoặc `Server=localhost` nếu dùng instance mặc định. Khởi động dịch vụ
SQL Server của instance đó, rồi chạy `dotnet run`.

**macOS và Linux:** cài Git và .NET 8 SDK, clone repo như trên, rồi kết nối tới một SQL Server qua TCP bằng tài
khoản SQL. Tài khoản cần có quyền tạo database hoặc quyền `db_owner` trên một database trống đã tạo sẵn. Chạy từ
thư mục gốc của repo, thay địa chỉ, tên đăng nhập và mật khẩu bằng thông tin SQL Server của mình.

```bash
export Grading__Enabled=true Grading__PublicRoles=true
export Grading__EndsUtc="$(date -u -v+1d '+%Y-%m-%dT%H:%M:%SZ' 2>/dev/null || date -u -d tomorrow '+%Y-%m-%dT%H:%M:%SZ')"
export ConnectionStrings__SaigonBite='Server=SQL_HOST,1433;Database=SaigonBite_Local;User Id=SQL_USER;Password=SQL_PASSWORD;TrustServerCertificate=True;MultipleActiveResultSets=True'
dotnet run --project src/SaigonBite.Web
```

**Linux x86-64 có Docker:** có thể tạo SQL Server 2022 ngay trên máy bằng Bash. Đặt mật khẩu mạnh có ít nhất
8 ký tự, gồm chữ hoa, chữ thường, số và ký tự đặc biệt.

```bash
read -r -s -p 'Mật khẩu cho tài khoản SQL sa: ' MSSQL_SA_PASSWORD
printf '\n'
export MSSQL_SA_PASSWORD
docker run --name saigonbite-sql -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD \
  -p 127.0.0.1:14330:1433 -d mcr.microsoft.com/mssql/server:2022-latest
unset MSSQL_SA_PASSWORD
docker logs --tail 30 saigonbite-sql
```

Đợi log có dòng **SQL Server is now ready for client connections**. Trong chuỗi kết nối Bash ở trên, dùng
`127.0.0.1,14330`, tài khoản `sa` và mật khẩu vừa đặt. Nếu container đã tạo và đang dừng, dùng `docker start saigonbite-sql`.
Với Mac Apple Silicon, dùng SQL Server trên một máy khác và chạy website trên Mac bằng lệnh Bash ở trên.
[Microsoft quy định nền tảng hỗ trợ cho container SQL Server](https://learn.microsoft.com/sql/linux/sql-server-linux-docker-container-deployment).

<a name="accounts-and-pages-to-try"></a>

## Tài khoản và luồng demo

Mở [Đăng nhập](http://localhost:5080/account/login) rồi bấm **Xem tài khoản demo**. Các vai trò dùng chung một
trang đăng nhập. Chọn tab **Khách du lịch** để thử tài khoản du lịch. Để đổi vai trò, đăng xuất rồi đăng nhập
tài khoản tiếp theo, hoặc dùng hồ sơ trình duyệt riêng cho từng vai trò. Các tab trong cùng hồ sơ dùng chung phiên.

| Vai trò | Số điện thoại hoặc email | Mật khẩu demo local | Trang sau khi đăng nhập |
|---|---|---|---|
| Khách nội địa | `0912345678` | `Customer@2026` | `/hubs` |
| Khách du lịch | `emma.wilson@example.com` | `Customer@2026` | `/hubs` |
| Nhân viên bếp Thủ Đức | `kitchen.td@saigonbite.vn` | `Staff@2026` | `/kitchen` |
| Quản trị | `admin@saigonbite.vn` | `Admin@2026` | `/admin` |
| Shipper | `shipper.an@saigonbite.vn` | `Staff@2026` | `/shipper` |

1. **Khách nội địa:** ở mục **Giao đến**, chọn **Landmark 81**, rồi chọn **Hub TD (Thủ Đức)**. Thêm món vào
   giỏ và đặt đơn bằng **COD**. Ghi lại mã đơn để tìm đúng đơn khi đổi vai trò. Mở [Đơn hàng](http://localhost:5080/orders) để theo dõi.
2. **Bếp Thủ Đức:** với đơn vừa đặt, bấm **Nhận đơn → Bắt đầu nấu → Báo sẵn sàng**.
3. **Quản trị:** mở [Phân công shipper](http://localhost:5080/admin/orders?status=Ready), chọn
   **Phạm Văn An** ở đúng đơn rồi bấm **Giao**.
4. **Shipper:** bấm **Đã lấy hàng, bắt đầu giao → Xác nhận đã thu tiền → Giao xong**. Đăng nhập lại bằng tài khoản
   khách để xem trạng thái **Đã giao**.
5. **Quản trị:** mở [Quản lý bếp](http://localhost:5080/admin/hubs), [Báo cáo doanh thu R1](http://localhost:5080/admin/reports/revenue)
   và [Báo cáo hiệu suất bếp R2](http://localhost:5080/admin/reports/utilization). Hub D1 đang đầy tải khi dùng
   dữ liệu mới, còn Hub TD có thể nhận đơn.

Luồng COD và thanh toán mô phỏng chạy được với dữ liệu mẫu. Tài khoản VNPay và PayPal chỉ cần khi thử cổng
Sandbox thật. Môi trường demo online có màn hình đổi vai trò riêng tại [Azure](https://saigonbite-g7.azurewebsites.net/demo).

<a name="configuration"></a>

## Cấu hình

Có thể đặt cấu hình trong `appsettings.json`, .NET User Secrets hoặc biến môi trường. Trong tên biến môi trường,
thay dấu `:` bằng hai dấu gạch dưới `__`. Chẳng hạn, `Seed:HistoryDays` trở thành `Seed__HistoryDays`.

| Khóa cấu hình | Mặc định | Công dụng |
|---|---|---|
| `ConnectionStrings:SaigonBite` | Instance mặc định trên máy | Chuỗi kết nối đến SQL Server |
| `ASPNETCORE_ENVIRONMENT` | `Development` khi chạy theo cấu hình `dotnet run` của dự án | `Production` ẩn danh sách tài khoản chạy local và hiển thị trang báo lỗi cho người dùng |
| `Seed:DemoData` | `true` | Đặt `false` để chỉ tạo bảng, bỏ qua bước nạp dữ liệu mẫu |
| `Seed:HistoryDays` | `30` | Số ngày có đơn mẫu để xem báo cáo |
| `Seed:AdminPassword`, `Seed:StaffPassword`, `Seed:CustomerPassword` | Theo bảng tài khoản demo | Mật khẩu tài khoản mẫu, được đọc khi nạp dữ liệu lần đầu |
| `Demo:PublicCustomerPassword` | Để trống | Khi được đặt, ứng dụng tạo hai tài khoản khách công khai và hiển thị chúng tại trang đăng nhập |
| `Clock:StartVietnamTime` | Để trống, dùng giờ Việt Nam thực tế | Cho đồng hồ ứng dụng bắt đầu từ mốc định trước, chẳng hạn `2026-11-30T15:00:00` |
| `VnPay:TmnCode`, `VnPay:HashSecret`, `VnPay:ReturnUrl`, `VnPay:RefundIpAddress` | Để trống | Thông tin kết nối VNPay Sandbox |
| `PayPal:ClientId`, `PayPal:Secret` | Để trống | Thông tin kết nối PayPal Sandbox |

Phí giao hàng tăng 20% trong khung giờ cao điểm từ 11:00 đến 13:00 và từ 17:30 đến 19:30 (BR4). Để thử hai ví dụ
trong báo cáo với tổng tiền 205.000 đồng và 269.000 đồng, đặt giờ khởi động thành 15:00 như trong bộ kiểm thử đầu cuối.

```powershell
$env:Clock__StartVietnamTime = (Get-Date).ToString("yyyy-MM-dd") + "T15:00:00"
dotnet run --project src/SaigonBite.Web
```

<a name="payment-gateways"></a>

## Cổng thanh toán

Khi để trống khóa Sandbox, ứng dụng dùng trang thanh toán mô phỏng để chạy thử luồng đặt đơn.

**VNPay Sandbox (Tier 4a, dành cho khách nội địa).** Bản tích hợp Sandbox cần địa chỉ HTTPS công khai để VNPay
đưa khách trở về `ReturnUrl` và gọi máy chủ qua đường dẫn `/checkout/vnpay/ipn`. Cấu hình đủ bốn khóa `VnPay`
trong bảng trên. Khi khởi động, ứng dụng kiểm tra `TmnCode` có 8 ký tự, `ReturnUrl` dùng HTTPS và
`RefundIpAddress` là địa chỉ IP. Nếu cấu hình thiếu hoặc sai, ứng dụng dừng với thông báo
*VNPay Sandbox requires TmnCode, HashSecret, HTTPS ReturnUrl and RefundIpAddress*.
[Xem cách đăng ký và cấu hình VNPay Sandbox](docs/part3/VNPAY_SANDBOX.md).

Trên trang VNPay Sandbox, chọn thẻ nội địa ngân hàng **NCB**. Nhập số thẻ thử `9704198526191432198`, tên chủ thẻ
`NGUYEN VAN A`, ngày phát hành `07/15` và OTP `123456`. Đơn chuyển sang **Đã thanh toán** sau khi ứng dụng nhận
thông báo IPN có chữ ký từ VNPay. Nếu vẫn hiện *Chờ VNPay xác nhận*, tải lại trang chi tiết đơn.

**PayPal (dành cho khách du lịch).** Để thử PayPal Orders v2 với tài khoản Developer Sandbox, dùng .NET User
Secrets để lưu khóa trên máy.

```powershell
dotnet user-secrets set "PayPal:ClientId" "<Client ID Sandbox>" --project src/SaigonBite.Web
dotnet user-secrets set "PayPal:Secret"   "<khóa bí mật Sandbox>" --project src/SaigonBite.Web
```

<a name="running-the-tests"></a>

## Chạy kiểm thử

<a name="unit-tests--160-xunit-tests"></a>

### Kiểm thử đơn vị với xUnit (160 ca)

```powershell
dotnet test tests/SaigonBite.Tests
```

Các bài kiểm thử dùng SQLite trong bộ nhớ và có thể chạy mà không cần SQL Server. Bộ kiểm thử bao gồm ca phân
lớp tương đương và giá trị biên cho phần tính giá (T-01…T-55, PR-01…PR-07), 15 ca chuyển trạng thái đơn không
hợp lệ (S-01…S-15), quy tắc chuyển trạng thái (SM-01…SM-07), phương thức thanh toán và chữ ký VNPay (VP-01…VP-04),
yêu cầu thay đổi (CR-01…CR-04), dịch vụ đơn hàng UC1 và quy tắc công suất bếp UC2.

Để xuất kết quả dạng HTML, chạy lệnh sau.

```powershell
dotnet test tests/SaigonBite.Tests --logger "html;LogFileName=unit.html" --results-directory TestResults
```

<a name="end-to-end-tests--8-playwright-tests-windows"></a>

### Kiểm thử đầu cuối với Playwright trên Windows (11 ca)

Script cần SQL Server có xác thực Windows, `sqlcmd` và Microsoft Edge. Script xóa và tạo lại cơ sở dữ liệu kiểm
thử `SaigonBite_E2E`, chạy ứng dụng ở [cổng 5090](http://localhost:5090) với đồng hồ khởi động lúc 15:00 giờ Việt
Nam, rồi chạy các ca E2E-01…E2E-11 trên Edge. Khi kết thúc, script dừng ứng dụng và lưu báo cáo TRX, HTML, ảnh
và bản ghi thao tác vào `tests/e2e-results/`. Dùng cơ sở dữ liệu riêng cho kiểm thử.

```powershell
powershell -ExecutionPolicy Bypass -File tests/run-e2e.ps1
```

SQL Server mặc định là `localhost`. Có thể đổi bằng tham số `-Server "localhost\SQLEXPRESS"` nếu dùng SQL Server
Express. Hai tham số khác là `-Database SaigonBite_E2E` và `-Url http://localhost:5090`.

Nếu đã tự khởi động website với dữ liệu mới và đồng hồ lúc 15:00, trỏ bộ kiểm thử đến website đang chạy.

```powershell
$env:SAIGONBITE_URL = "http://localhost:5080"
$env:E2E_BROWSER_CHANNEL = "chrome"   # Tùy chọn: dùng Chrome thay Edge
$env:E2E_HEADED = "1"                 # Tùy chọn: hiện cửa sổ trình duyệt
dotnet test tests/SaigonBite.E2E
```

Để xem lại từng thao tác, mở tệp trong `tests/e2e-results/traces/` bằng [Playwright Trace Viewer](https://trace.playwright.dev)
hoặc chạy `pwsh tests/SaigonBite.E2E/bin/Release/net8.0/playwright.ps1 show-trace <tệp.zip>`.

<a name="continuous-integration"></a>

### Kiểm thử tự động trên GitHub

GitHub Actions kiểm tra bản build với chế độ xem cảnh báo là lỗi, chạy kiểm thử đơn vị, sau đó khởi động ứng dụng
với SQL Server LocalDB và chạy Playwright trên Chrome. Kết quả TRX và HTML nằm trong gói
`saigonbite-part3-verification` của mỗi lượt chạy. [Xem cấu hình workflow](.github/workflows/part3.yml).

<a name="deployment"></a>

## Triển khai

Bản chấm chạy ASP.NET Core 8 trên Azure App Service và lưu dữ liệu ở Azure SQL Database. [Cấu hình website chấm](docs/part3/GRADING_DEMO.md).

<a name="troubleshooting"></a>

## Xử lý lỗi thường gặp

| Lỗi hoặc triệu chứng | Cách xử lý |
|---|---|
| PowerShell không nhận lệnh `sqllocaldb` | Cài thành phần LocalDB rồi mở lại PowerShell. Có thể chạy `SqlLocalDB.exe` bằng đường dẫn đầy đủ trong thư mục công cụ SQL Server. |
| `A network-related or instance-specific error occurred while establishing a connection to SQL Server` | Khởi động SQL Server hoặc chạy `sqllocaldb start MSSQLLocalDB`. Kiểm tra tên máy chủ ở phần `Server=` của chuỗi kết nối. |
| `Login failed for user` hoặc `CREATE DATABASE permission denied` | Kiểm tra thông tin đăng nhập. Dùng tài khoản có quyền tạo cơ sở dữ liệu, hoặc tạo trước cơ sở dữ liệu trống theo tên trong chuỗi kết nối và cấp quyền `db_owner`. |
| `The certificate chain was issued by an authority that is not trusted` | Kiểm tra chuỗi kết nối local có `TrustServerCertificate=True`. |
| `address already in use` trên cổng 5080 | Chạy `dotnet run --project src/SaigonBite.Web -- --urls http://localhost:5081` rồi mở [cổng 5081](http://localhost:5081/). |
| Website dừng khi khởi động và báo lỗi cấu hình VNPay | Đặt đủ bốn khóa `VnPay` cùng lúc, hoặc để trống cả bốn để dùng thanh toán mô phỏng. |
| Không thấy nút **Xem tài khoản demo** | Khi chạy local, dùng cấu hình `Development` mặc định của `dotnet run`. Nếu cần, nhập trực tiếp tài khoản trong bảng demo. |
| Muốn thử lại với bộ dữ liệu mẫu như ban đầu | Đổi tên trong phần `Database=` của chuỗi kết nối rồi chạy lại để ứng dụng tạo cơ sở dữ liệu mới. |
| `run-e2e.ps1 cannot be loaded because running scripts is disabled` | Chạy `powershell -ExecutionPolicy Bypass -File tests/run-e2e.ps1`. |
| Playwright báo `Executable doesn't exist` hoặc `Chromium distribution 'msedge' is not found` | Cài Microsoft Edge, hoặc nếu đã có Chrome thì đặt `$env:E2E_BROWSER_CHANNEL = "chrome"`. |
| Tổng tiền kiểm thử khác kết quả mong đợi | Dùng dữ liệu mới và đặt `Clock__StartVietnamTime` ở mốc 15:00. Có thể dùng `run-e2e.ps1` để tạo lại cơ sở dữ liệu kiểm thử riêng và đặt giờ tự động. |

<a name="repository-layout"></a>

## Cấu trúc thư mục

```
src/
  SaigonBite.Web/        Tầng web: controller, Razor, view model, đăng ký dịch vụ và tệp tĩnh
  SaigonBite.Business/   Tính giá, trạng thái đơn, thanh toán, đơn hàng (UC1), quản lý bếp (UC2),
                         báo cáo R1/R2, bảng điều khiển, tài khoản và dữ liệu mẫu
  SaigonBite.Data/       Mô hình EF Core, SaigonBiteDbContext và migration
tests/
  SaigonBite.Tests/      Kiểm thử đơn vị bằng xUnit
  SaigonBite.E2E/        Kiểm thử đầu cuối E2E-01…E2E-11 bằng Playwright cho .NET
  run-e2e.ps1            Script chạy kiểm thử đầu cuối với cơ sở dữ liệu kiểm thử riêng
.github/workflows/       Cấu hình GitHub Actions (part3.yml)
docs/part1/              Báo cáo yêu cầu Part 1 v1.0 và bản cập nhật Tier 4 v1.1
docs/part2/              Báo cáo thiết kế, slide Design Review và tệp README của Part 2
docs/part3/              Minh chứng kiểm thử, hướng dẫn VNPay, kịch bản demo và thuyết trình
design/                  Logo, sơ đồ UML và kiến trúc, mẫu giao diện, ảnh chụp và nguồn ảnh
tools/                   Script tạo báo cáo, slide, sơ đồ, ảnh, video demo và gói triển khai
```

<a name="documents"></a>

## Tài liệu

| Tài liệu | Vị trí |
|---|---|
| Mã nguồn và hồ sơ Final | [Bản nộp v1.1.0](https://github.com/bminhnemhoi/saigonbite-g7/releases/tag/v1.1.0) |
| Minh chứng kiểm thử Part 3, gồm kết quả kiểm thử đơn vị và đầu cuối, ảnh chụp và kiểm thử thủ công | [docs/part3/evidence/](docs/part3/evidence/) |
| Kịch bản demo và thuyết trình | [Kịch bản demo](docs/part3/KICH_BAN_DEMO_PART3.md), [Kịch bản thuyết trình](docs/part3/KICH_BAN_THUYET_TRINH_PART3.md) |
| Đăng ký và cấu hình VNPay Sandbox | [docs/part3/VNPAY_SANDBOX.md](docs/part3/VNPAY_SANDBOX.md) |
| Báo cáo thiết kế và slide Part 2 | [docs/part2/](docs/part2/) |
| Báo cáo yêu cầu Part 1 v1.1 (cập nhật cho Tier 4) | [Báo cáo Part 1](docs/part1/TeamG7_Part1_Report_v1.1_Tier4.pdf) |
| Mẫu Figma cho khách nội địa, khách du lịch và quản trị | [Xem mẫu tương tác](https://www.figma.com/proto/ADppt5rvGp5uS6E7Bb8X7G/SaigonBite-%E2%80%93-Team-G7-%E2%80%93-Part-2-UI-UX?node-id=2-603&p=f&scaling=scale-down-width&content-scaling=fixed&page-id=2%3A104&starting-point-node-id=2%3A603&show-proto-sidebar=1) · [Tệp thiết kế](https://www.figma.com/design/ADppt5rvGp5uS6E7Bb8X7G/SaigonBite-%E2%80%93-Team-G7-%E2%80%93-Part-2-UI-UX) |

<a name="rebuilding-the-design-artefacts"></a>

### Tạo lại sơ đồ và tài liệu thiết kế

Cần Python 3.12 với Pillow, python-docx, openpyxl và Playwright, cùng Microsoft Edge, Graphviz (`dot`) và Node.js.
Bước xuất PDF dùng Microsoft Word và PowerPoint.

```bash
python tools/diagrams/sequences.py design/uml/out          # Sơ đồ tuần tự (SVG)
python tools/diagrams/ucdiag.py design/uml/out             # Sơ đồ ca sử dụng (SVG)
python tools/diagrams/structural2.py design/uml/out        # Sơ đồ lớp, trạng thái và ER (Graphviz)
python tools/diagrams/part3_diagrams.py <out-dir>          # Sơ đồ thành phần, thanh toán và triển khai Part 3
python tools/ui/shoot.py design/ui                         # Ảnh chụp giao diện và vùng tương tác
```

Script `tools/report/finalize_part3.ps1` tạo báo cáo, slide và Team Workbook Part 3 từ kết quả kiểm thử.
Script `tools/finalize_part2.py` tạo gói tài liệu Part 2.

<a name="image-credits"></a>

## Nguồn hình ảnh

Ảnh món ăn và thành phố đến từ Wikimedia Commons theo giấy phép CC0, CC BY và CC BY-SA. Logo của các cổng thanh
toán dùng để nhận diện phương thức thanh toán và thuộc về các chủ sở hữu tương ứng.
[Xem danh sách tác giả và nguồn ảnh](design/credits/IMAGE_CREDITS.md).
