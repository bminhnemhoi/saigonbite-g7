<p align="center"><img src="design/brand/logo-horizontal.png" alt="SaigonBite" width="420"></p>

# SaigonBite – cloud-kitchen food delivery hub

[![Part 3 verification](https://github.com/bminhnemhoi/saigonbite-g7/actions/workflows/part3.yml/badge.svg)](https://github.com/bminhnemhoi/saigonbite-g7/actions/workflows/part3.yml)
[![Part 3 release](https://img.shields.io/badge/Part%203-v1.0.0-blue)](https://github.com/bminhnemhoi/saigonbite-g7/releases/tag/v1.0.0)

Team G7 · Introduction to Software Engineering · Sem01_2627 · Ton Duc Thang University
Instructor: Phạm Thái Kỳ Trung · **Technology tier: Tier 4**

SaigonBite is a delivery-only kitchen network in Ho Chi Minh City. One web app serves two kinds of customers:
Local Customers sign in with a Vietnamese phone number and pay by COD, MoMo, VNPay or ZaloPay; Foreign Tourists
sign in with a passport and email and pay by Apple Pay, PayPal or COD. Prices follow the load of each kitchen hub:
a quiet hub gives 10% off, a hub at 90% or more stops taking orders, and every price is calculated in the fixed
BR10 order. Kitchen staff, shippers and the System Admin each have their own pages.

- **Chạy trực tiếp trên máy:** [Hướng dẫn Windows](#quick-start) · [macOS và Linux](#step-by-step-setup)
- **Demo online:** [SaigonBite trên Somee](https://saigonbite-g7.somee.com/demo)
- **Bản nộp Part 3:** [Release v1.0.0](https://github.com/bminhnemhoi/saigonbite-g7/releases/tag/v1.0.0) có báo cáo, slide, video demo và Team Workbook.

## Contents

1. [Team and use cases](#team-and-use-cases)
2. [Technology](#technology)
3. [Chạy website trên Windows](#quick-start)
4. [Dùng SQL Server khác, macOS hoặc Linux](#step-by-step-setup)
5. [Tài khoản và luồng demo](#accounts-and-pages-to-try)
6. [Configuration](#configuration)
7. [Payment gateways](#payment-gateways)
8. [Running the tests](#running-the-tests)
9. [Deployment](#deployment)
10. [Troubleshooting](#troubleshooting)
11. [Repository layout](#repository-layout)
12. [Documents](#documents)

## Team and use cases

| | Owner | Scope |
|---|---|---|
| **UC1 Place and Manage Orders** | Lê Xuân Khánh (524H0055) | place, track, edit and cancel orders · pricing and payment module BR1–BR14 · Manage Deliveries · Revenue Report R1 · Tier 4 (a) VNPay Sandbox · Change Request (ZaloPay) · GitHub Actions · Somee deployment |
| **UC2 Manage Hubs & Capacity** | Ngô Bình Minh (524H0169) | hub CRUD and live load · Hub Utilization Report R2 · accounts, menu, vouchers, heavy-rain flag · Tier 4 (b) admin dashboard |
| Tier 4 (c) Playwright E2E tests | both | Local and Tourist orders, kitchen and shipper transitions, an invalid transition, R1 and R2 |

## Technology

| Part | Used |
|---|---|
| Web | ASP.NET Core MVC (.NET 8), Razor views, Bootstrap 5.3, Chart.js, cookie authentication with roles, Vietnamese / English switch |
| Business rules | `SaigonBite.Business`: `PricingService` (BR1–BR12), `OrderStateMachine`, payment strategies and `PaymentStrategyResolver` (BR13, BR14) |
| Data | Entity Framework Core 8 Code First, SQL Server (2019, 2022, Express or LocalDB) |
| Payments | VNPay Sandbox and PayPal Orders v2 integrations, with simulated payment for demos |
| Tests | xUnit (160 unit tests), Playwright for .NET (8 end-to-end tests), GitHub Actions |
| Hosting | Somee (Windows, IIS, ASP.NET Core 8, SQL Server 2022 Express) |

The solution has three projects, one per layer. Controllers only read the request and call one service; every
business rule lives in `SaigonBite.Business`. More detail: [src/README.md](src/README.md).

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
git clone https://github.com/bminhnemhoi/saigonbite-g7.git
cd saigonbite-g7
sqllocaldb start MSSQLLocalDB
$env:ConnectionStrings__SaigonBite = 'Server=(localdb)\MSSQLLocalDB;Database=SaigonBite_Local;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True'
dotnet run --project src/SaigonBite.Web
```

- Nếu LocalDB báo chưa có instance `MSSQLLocalDB`, chạy `sqllocaldb create MSSQLLocalDB`, rồi chạy lại từ dòng `sqllocaldb start MSSQLLocalDB`.
- Lần đầu, `dotnet run` tải các gói NuGet, build dự án, tạo database `SaigonBite_Local` và nạp dữ liệu mẫu. Ứng dụng tự áp dụng migration, seed bếp, menu, tài khoản và đơn mẫu cho hai báo cáo.
- Khi PowerShell hiện **Now listening on: http://localhost:5080**, mở [trang chủ local](http://localhost:5080/) hoặc [trang đăng nhập local](http://localhost:5080/account/login). Giữ cửa sổ PowerShell mở trong lúc sử dụng.
- Nếu cổng 5080 đang bận, chạy `dotnet run --project src/SaigonBite.Web -- --urls http://localhost:5081` và truy cập [cổng 5081](http://localhost:5081/).
- **Dừng server** bằng **Ctrl+C**. Lần chạy tiếp theo, dùng lại cùng chuỗi kết nối để giữ đơn đã tạo. Muốn thử với dữ liệu mẫu mới, đổi `Database=SaigonBite_Local` thành tên mới, chẳng hạn `Database=SaigonBite_Local_2`, rồi chạy lại.

Lệnh clone mở nhánh mặc định `main`. Nếu cần chạy đúng mã nguồn bản nộp, dùng `git checkout v1.0.0` sau khi clone và trước khi chạy website.

<a name="step-by-step-setup"></a>

## Dùng SQL Server khác, macOS hoặc Linux

**Windows có sẵn SQL Server:** thay phần `Server=` trong lệnh PowerShell bằng `Server=localhost\SQLEXPRESS` nếu
dùng instance Express tên `SQLEXPRESS`, hoặc `Server=localhost` nếu dùng instance mặc định. Khởi động dịch vụ
SQL Server của instance đó, rồi chạy `dotnet run`.

**macOS và Linux:** cài Git và .NET 8 SDK, clone repo như trên, rồi kết nối tới một SQL Server qua TCP bằng tài
khoản SQL. Tài khoản cần có quyền tạo database hoặc quyền `db_owner` trên một database trống đã tạo sẵn. Chạy từ
thư mục gốc của repo, thay địa chỉ, tên đăng nhập và mật khẩu bằng thông tin SQL Server của mình.

```bash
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
Sandbox thật. Môi trường demo online có màn hình đổi vai trò riêng tại [Somee](https://saigonbite-g7.somee.com/demo).

## Configuration

Every setting can come from `appsettings.json`, user secrets or an environment variable. In environment variables
the `:` of a key becomes `__` (two underscores), for example `Seed:HistoryDays` → `Seed__HistoryDays`.

| Key | Default | What it does |
|---|---|---|
| `ConnectionStrings:SaigonBite` | local default instance | SQL Server database of the app |
| `ASPNETCORE_ENVIRONMENT` | `Development` with `dotnet run` | `Production` hides the local account list and shows friendly error pages |
| `Seed:DemoData` | `true` | `false` creates the tables only, without demo data |
| `Seed:HistoryDays` | `30` | days of past orders created for the reports |
| `Seed:AdminPassword`, `Seed:StaffPassword`, `Seed:CustomerPassword` | the passwords in the table above | private passwords for the seeded accounts; read only when the database is first filled |
| `Demo:PublicCustomerPassword` | empty | when set, two public customer demo accounts are created and listed on the sign-in page (used on the hosted app) |
| `Clock:StartVietnamTime` | empty (real Vietnam time) | starts the app clock at a fixed moment, e.g. `2026-11-30T15:00:00` |
| `VnPay:TmnCode`, `VnPay:HashSecret`, `VnPay:ReturnUrl`, `VnPay:RefundIpAddress` | empty | VNPay Sandbox merchant settings, see below |
| `PayPal:ClientId`, `PayPal:Secret` | empty | PayPal sandbox app keys, see below |

Prices depend on the time of day: from 11:00 to 13:00 and from 17:30 to 19:30 the delivery fee has a 20%
rush-hour surcharge (BR4). To get the same totals as the report's worked examples (205,000 and 269,000 VND),
start the clock outside these hours, as the end-to-end tests do:

```powershell
$env:Clock__StartVietnamTime = (Get-Date).ToString("yyyy-MM-dd") + "T15:00:00"
dotnet run --project src/SaigonBite.Web
```

## Payment gateways

Without keys both gateways use a clearly labelled simulated page, so the full order flow works on any machine.

**VNPay Sandbox (Tier 4 a, Local Customers).** The live sandbox needs a public HTTPS address, because VNPay sends
the customer back to `ReturnUrl` and calls the IPN address `/checkout/vnpay/ipn` from the internet. Set all four
`VnPay` keys together when configuring a host for Sandbox.
The app checks them at start: `TmnCode` has 8 characters, `ReturnUrl` is an HTTPS address and `RefundIpAddress`
is an IP address; if only some are set or one is wrong, it stops with the message *VNPay Sandbox requires
TmnCode, HashSecret, HTTPS ReturnUrl and RefundIpAddress*. Registration and settings:
[docs/part3/VNPAY_SANDBOX.md](docs/part3/VNPAY_SANDBOX.md).

Test card on the VNPay sandbox page (VNPay's published test data): domestic card, bank **NCB**, card number
`9704198526191432198`, holder `NGUYEN VAN A`, issue date `07/15`, OTP `123456`. The payment becomes **Paid** when
VNPay's signed IPN arrives; refresh the order page if it still shows *Chờ VNPay xác nhận*.

**PayPal (Foreign Tourists).** The Orders v2 client is in the code. To use a PayPal Developer sandbox app, store its
keys on your machine; they are never committed:

```powershell
dotnet user-secrets set "PayPal:ClientId" "<sandbox client id>" --project src/SaigonBite.Web
dotnet user-secrets set "PayPal:Secret"   "<sandbox secret>"    --project src/SaigonBite.Web
```

## Running the tests

### Unit tests – 160 xUnit tests

```powershell
dotnet test tests/SaigonBite.Tests
```

They use an in-memory SQLite database, so SQL Server is not needed. They cover the EP/BVA pricing cases
(T-01…T-55, PR-01…PR-07), the 15 invalid order transitions (S-01…S-15) and the state machine (SM-01…SM-07),
payment strategies and VNPay signing (VP-01…VP-04), the Change Request (CR-01…CR-04), UC1 order service and UC2
hub rules.

For an HTML report:

```powershell
dotnet test tests/SaigonBite.Tests --logger "html;LogFileName=unit.html" --results-directory TestResults
```

### End-to-end tests – 8 Playwright tests (Windows)

```powershell
powershell -ExecutionPolicy Bypass -File tests/run-e2e.ps1
```

The script needs SQL Server on `localhost` with Windows sign-in, `sqlcmd` and Microsoft Edge. It

1. drops and recreates the test database `SaigonBite_E2E`;
2. builds the solution and starts the app on <http://localhost:5090> with the clock at 15:00 Vietnam time;
3. runs E2E-01…E2E-08 in headless Edge;
4. stops the app and keeps `e2e.trx`, `e2e.html`, Playwright traces and screenshots in `tests/e2e-results/`.

Options: `-Server "localhost\SQLEXPRESS"`, `-Database SaigonBite_E2E`, `-Url http://localhost:5090`.

To run the suite against an app you started yourself (on a fresh database, clock at 15:00):

```powershell
$env:SAIGONBITE_URL = "http://localhost:5080"
$env:E2E_BROWSER_CHANNEL = "chrome"   # optional: Chrome instead of Edge
$env:E2E_HEADED = "1"                 # optional: show the browser
dotnet test tests/SaigonBite.E2E
```

To replay a test step by step, drop a file from `tests/e2e-results/traces/` onto <https://trace.playwright.dev>, or run
`pwsh tests/SaigonBite.E2E/bin/Release/net8.0/playwright.ps1 show-trace <trace.zip>`.

### Continuous integration

[.github/workflows/part3.yml](.github/workflows/part3.yml) runs on every push to `main` and on pull requests that
change the code: it builds with warnings as errors, runs the unit tests, then starts the app on SQL Server LocalDB and runs the Playwright suite in Chrome.
The TRX and HTML results are kept as the run's artifact `saigonbite-part3-verification`.

## Deployment

The hosted copy runs on Somee (Windows, IIS, ASP.NET Core 8, SQL Server 2022 Express). To deploy to a similar host:

1. Create an empty SQL Server database on the host and note its connection string.
2. Build the package:

   ```powershell
   powershell -ExecutionPolicy Bypass -File tools/deploy/publish.ps1 -ConnectionString "<host connection string>"
   ```

   It writes `publish/app/` and `publish/SaigonBite-publish.zip`. The connection string (and PayPal keys, if
   given with `-PayPalClientId` and `-PayPalSecret`) go only into `publish/app/web.config` as environment
   variables; `publish/` is ignored by Git.
3. Add the other host settings to the same `environmentVariables` block of `web.config` or the host's panel:
   the `Seed:*Password` keys (before the first start), `Demo:PublicCustomerPassword` if wanted, and the four
   `VnPay` keys.
4. Upload the content of `publish/app/` to the site's `wwwroot`. The first request applies the migration and
   loads the demo data.

Keep the configured `web.config` out of Git and change hosting passwords after the course.

## Troubleshooting

| Problem | What to do |
|---|---|
| `sqllocaldb` is not recognized | Install the LocalDB component and reopen PowerShell. If needed, use the full path to `SqlLocalDB.exe` in the installed SQL Server tools folder. |
| `A network-related or instance-specific error occurred while establishing a connection to SQL Server` | SQL Server is not running or the server name is wrong. Start the service (or `sqllocaldb start MSSQLLocalDB`) and check the `Server=` value in the PowerShell or Bash command above. |
| `Login failed for user` / `CREATE DATABASE permission denied` | The account cannot create the database. Use an account with that right, or create an empty database with the name in your connection string and give the account `db_owner` on it. |
| `The certificate chain was issued by an authority that is not trusted` | Keep `TrustServerCertificate=True` in the connection string. |
| `Failed to bind to address http://127.0.0.1:5080: address already in use` | Run `dotnet run --project src/SaigonBite.Web -- --urls http://localhost:5081` and open the printed URL. |
| The app stops at start with a VNPay options error | Only some `VnPay` keys are set. Set all four or remove all of them. |
| No demo accounts on the sign-in page | The list shows only in Development, or on a host where `Demo:PublicCustomerPassword` is set. The accounts still exist; use the table above. |
| Old data after changing code | Use a new `Database=` name in the connection string, then restart to seed a fresh copy. |
| `run-e2e.ps1 cannot be loaded because running scripts is disabled` | Run it with `powershell -ExecutionPolicy Bypass -File tests/run-e2e.ps1`. |
| Playwright: `Executable doesn't exist` / `Chromium distribution 'msedge' is not found` | Install Microsoft Edge, or set `$env:E2E_BROWSER_CHANNEL = "chrome"` with Google Chrome installed. |
| End-to-end totals differ from the expected values | The app clock is in rush hour, or the database already has orders. Use `run-e2e.ps1`, or a fresh database with `Clock__StartVietnamTime` at 15:00. |

## Repository layout

```
src/
  SaigonBite.Web/        presentation: controllers, Razor views, view models, DI registration, static files
  SaigonBite.Business/   business rules: pricing, order state machine, payments (VNPay, PayPal), orders (UC1),
                         hubs and load (UC2), reports R1 and R2, dashboard, accounts, demo-data seeders
  SaigonBite.Data/       EF Core model, SaigonBiteDbContext, migration
tests/
  SaigonBite.Tests/      xUnit unit tests
  SaigonBite.E2E/        Playwright for .NET end-to-end tests E2E-01…E2E-08
  run-e2e.ps1            one-command end-to-end run on a fresh database
.github/workflows/       GitHub Actions (part3.yml)
docs/part1/              Part 1 requirements report v1.0 and the Tier 4 revision v1.1
docs/part2/              Part 2 design report, Design Review slides, readme
docs/part3/              Part 3 evidence (TRX, HTML, screenshots), VNPay guide, demo and presentation scripts
design/                  logo, UML and architecture diagrams, UI prototype and screenshots, Figma plugin, image credits
tools/                   generators for diagrams, screenshots, report, slides and demo video; deploy script
```

## Documents

| Document | Where |
|---|---|
| Part 3 report, slides, demo video, Team Workbook, Contribution Statement | [Release v1.0.0](https://github.com/bminhnemhoi/saigonbite-g7/releases/tag/v1.0.0) |
| Part 3 test evidence (unit and E2E results, screenshots, manual checks) | [docs/part3/evidence/](docs/part3/evidence/) |
| Demo script and presentation script (Vietnamese) | [docs/part3/KICH_BAN_DEMO_PART3.md](docs/part3/KICH_BAN_DEMO_PART3.md), [docs/part3/KICH_BAN_THUYET_TRINH_PART3.md](docs/part3/KICH_BAN_THUYET_TRINH_PART3.md) |
| VNPay Sandbox registration and settings (Vietnamese) | [docs/part3/VNPAY_SANDBOX.md](docs/part3/VNPAY_SANDBOX.md) |
| Part 2 design report and slides | [docs/part2/](docs/part2/) |
| Part 1 requirements report v1.1 (Tier 4 revision) | [docs/part1/TeamG7_Part1_Report_v1.1_Tier4.pdf](docs/part1/TeamG7_Part1_Report_v1.1_Tier4.pdf) |
| Figma prototype (Local customer, Foreign tourist, Admin) | [Open in Present mode](https://www.figma.com/proto/ADppt5rvGp5uS6E7Bb8X7G/SaigonBite-%E2%80%93-Team-G7-%E2%80%93-Part-2-UI-UX?node-id=2-603&p=f&scaling=scale-down-width&content-scaling=fixed&page-id=2%3A104&starting-point-node-id=2%3A603&show-proto-sidebar=1) · [design file](https://www.figma.com/design/ADppt5rvGp5uS6E7Bb8X7G/SaigonBite-%E2%80%93-Team-G7-%E2%80%93-Part-2-UI-UX) |

### Rebuilding the design artefacts

Requirements: Python 3.12 with Pillow, python-docx, openpyxl and Playwright; Microsoft Edge; Graphviz `dot`;
Node.js; Microsoft Word and PowerPoint for the PDF exports.

```bash
python tools/diagrams/sequences.py design/uml/out          # sequence diagrams (SVG)
python tools/diagrams/ucdiag.py design/uml/out             # use case diagram (SVG)
python tools/diagrams/structural2.py design/uml/out        # class, state and ER diagrams (Graphviz)
python tools/diagrams/part3_diagrams.py <out-dir>          # Part 3 component, strategy and deployment diagrams
python tools/ui/shoot.py design/ui                         # screenshots + prototype hot-spots
```

The Part 3 report, slides and Team Workbook are built from the test results by
`tools/report/finalize_part3.ps1`; the Part 2 package by `tools/finalize_part2.py`.

## Image credits

Food and city photographs come from Wikimedia Commons under CC0, CC BY and CC BY-SA licences; the full list with
authors and sources is in [design/credits/IMAGE_CREDITS.md](design/credits/IMAGE_CREDITS.md). Payment provider logos
are used only to label payment buttons and remain trademarks of their owners.
