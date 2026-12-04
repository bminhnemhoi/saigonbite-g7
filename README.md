<p align="center"><img src="design/brand/logo-horizontal.png" alt="SaigonBite" width="420"></p>

# SaigonBite – cloud-kitchen food delivery hub

[![Part 3 verification](https://github.com/bminhnemhoi/saigonbite-g7/actions/workflows/part3.yml/badge.svg)](https://github.com/bminhnemhoi/saigonbite-g7/actions/workflows/part3.yml)
[![Release](https://img.shields.io/github/v/release/bminhnemhoi/saigonbite-g7)](https://github.com/bminhnemhoi/saigonbite-g7/releases/tag/v1.0.0)

Team G7 · Introduction to Software Engineering · Sem01_2627 · Ton Duc Thang University
Instructor: Phạm Thái Kỳ Trung · **Technology tier: Tier 4**

SaigonBite is a delivery-only kitchen network in Ho Chi Minh City. One web app serves two kinds of customers:
Local Customers sign in with a Vietnamese phone number and pay by COD, MoMo, VNPay or ZaloPay; Foreign Tourists
sign in with a passport and email and pay by Apple Pay, PayPal or COD. Prices follow the load of each kitchen hub:
a quiet hub gives 10% off, a hub at 90% or more stops taking orders, and every price is calculated in the fixed
BR10 order. Kitchen staff, shippers and the System Admin each have their own pages.

## Dành cho thầy chấm bài

[Mở bản dùng thử SaigonBite](https://saigonbite-g7.azurewebsites.net/demo). Thầy có thể đặt đơn với tài khoản mẫu, đổi vai để xử lý cùng một đơn, hoặc mở thẳng phần quản lý bếp và hai báo cáo. [Hướng dẫn chấm từng bước](docs/part3/GRADING_DEMO.md).

[Bản nộp Part 3 có tag v1.0.0](https://github.com/bminhnemhoi/saigonbite-g7/releases/tag/v1.0.0) lưu mã nguồn và tài liệu của lần nộp. Bản dùng thử trên Azure có các cải tiến thao tác sau lần nộp.

## Contents

1. [Team and use cases](#team-and-use-cases)
2. [Technology](#technology)
3. [Quick start](#quick-start)
4. [Step-by-step setup](#step-by-step-setup)
5. [Accounts and pages to try](#accounts-and-pages-to-try)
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
| Payments | VNPay Sandbox (live on the hosted app), PayPal Orders v2 client (simulated approval without keys) |
| Tests | xUnit (160 unit tests), Playwright for .NET (8 end-to-end tests), GitHub Actions |
| Hosting | Somee (Windows, IIS, ASP.NET Core 8, SQL Server 2022 Express) |

The solution has three projects, one per layer. Controllers only read the request and call one service; every
business rule lives in `SaigonBite.Business`. More detail: [src/README.md](src/README.md).

## Quick start

On Windows with the .NET 8 SDK and a local SQL Server that accepts Windows sign-in:

```powershell
git clone https://github.com/bminhnemhoi/saigonbite-g7.git
cd saigonbite-g7
dotnet run --project src/SaigonBite.Web
```

Open <http://localhost:5080> and click **Xem tài khoản demo / View demo accounts** on the sign-in page.
The first start creates the database `SaigonBite` and fills it with demo data. If your SQL Server is not the
default instance on `localhost`, set the connection string first (step 3 below).

## Step-by-step setup

### 1. Install the tools

| Tool | Needed for | Check |
|---|---|---|
| [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) | build and run | `dotnet --list-sdks` shows a line starting with `8.0` |
| SQL Server 2019 or 2022 – Express, Developer or LocalDB | the database | `sqlcmd -S localhost -E -C -Q "SELECT @@VERSION"` (or connect in SSMS) |
| Git | cloning | `git --version` |
| Microsoft Edge (or Google Chrome) | end-to-end tests only | already installed on Windows 10/11 |
| Visual Studio 2022 17.8+ or VS Code with C# Dev Kit | optional, for editing and debugging | |

No separate database tool, SQL script or `dotnet ef` command is needed: the app applies its own migration on start.

On macOS or Linux, run SQL Server in Docker and use a SQL login instead of Windows sign-in:

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=<a strong password>" -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
```

### 2. Clone the repository

```powershell
git clone https://github.com/bminhnemhoi/saigonbite-g7.git
cd saigonbite-g7
git checkout v1.0.0        # optional: the exact code of the release
```

Use the tag to reproduce the original submission. Use the Azure demo link above to try the updated grading workflow.

### 3. Point the app at your SQL Server

The default connection string in [src/SaigonBite.Web/appsettings.json](src/SaigonBite.Web/appsettings.json) is

```
Server=localhost;Database=SaigonBite;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
```

Keep it if SQL Server is the default instance on your machine. Otherwise pick the `Server=` part that matches
your installation:

| Your SQL Server | Connection string |
|---|---|
| Default instance | `Server=localhost;Database=SaigonBite;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true` |
| SQL Server Express | `Server=localhost\SQLEXPRESS;Database=SaigonBite;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true` |
| LocalDB (comes with Visual Studio) | `Server=(localdb)\MSSQLLocalDB;Database=SaigonBite;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true` |
| Docker or a SQL login | `Server=localhost,1433;Database=SaigonBite;User Id=sa;Password=<your password>;TrustServerCertificate=True;MultipleActiveResultSets=true` |

Set it in one of these ways instead of editing `appsettings.json`, so no password ends up in Git:

```powershell
# PowerShell – for the current window only
$env:ConnectionStrings__SaigonBite = "Server=(localdb)\MSSQLLocalDB;Database=SaigonBite;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"

# or keep it for this project on your machine (user secrets, read in Development)
dotnet user-secrets set "ConnectionStrings:SaigonBite" "<connection string>" --project src/SaigonBite.Web
```

```bash
# bash / zsh
export ConnectionStrings__SaigonBite="Server=localhost,1433;Database=SaigonBite;User Id=sa;Password=<your password>;TrustServerCertificate=True;MultipleActiveResultSets=true"
```

With LocalDB, start the instance once if it is stopped: `sqllocaldb start MSSQLLocalDB`.
The account in the connection string must be allowed to create a database (or own an empty database named in it).

### 4. Build and run

```powershell
dotnet build SaigonBite.sln
dotnet run --project src/SaigonBite.Web
```

The app listens on <http://localhost:5080> in the Development environment. To use another port:
`dotnet run --project src/SaigonBite.Web --urls http://localhost:5081`.

In Visual Studio: open `SaigonBite.sln`, set **SaigonBite.Web** as the startup project and press **F5**.

On the first start the app:

1. applies the EF Core migration `InitialCreate` (16 tables) to the database in the connection string;
2. loads the demo data: 5 hubs (Hub GV inactive), 3 brands with their menus, 6 delivery areas with stored
   distances, vouchers, one account per role and 30 days of priced orders for the reports;
3. skips both steps on later starts, so your own orders stay.

The first start therefore takes longer than the next ones. Stop the app with **Ctrl+C**.

### 5. Start again with fresh data

Drop the database and run the app again:

```powershell
sqlcmd -S localhost -E -C -Q "ALTER DATABASE [SaigonBite] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [SaigonBite];"
```

(Use your own `-S` server name, or delete the database in SQL Server Management Studio.)

## Accounts and pages to try

Seeded accounts of a local run. In the Development environment the sign-in page lists them under
**Xem tài khoản demo / View demo accounts**.

| Role | Sign in with | Password | Start page |
|---|---|---|---|
| Local customer | `0912345678` | `Customer@2026` | `/` → choose a delivery area, a hub and dishes |
| Foreign tourist | `emma.wilson@example.com` (tab **Tourist**) | `Customer@2026` | `/` |
| System Admin | `admin@saigonbite.vn` | `Admin@2026` | `/admin` |
| Kitchen staff, Hub TD | `kitchen.td@saigonbite.vn` | `Staff@2026` | `/kitchen` |
| Kitchen staff, other hubs | `kitchen.d1@`, `kitchen.bt@`, `kitchen.q7@saigonbite.vn` | `Staff@2026` | `/kitchen` |
| Shipper | `shipper.an@`, `shipper.binh@`, `shipper.cuong@saigonbite.vn` | `Staff@2026` | `/shipper` |

Use a separate browser profile (or a private window) for each role, because one browser keeps one sign-in.

A short tour that covers both use cases:

1. **UC1 – customer.** Sign in as the local customer, add dishes, open the cart and checkout. The price breakdown
   shows subtotal, hub discount, voucher, delivery fee, rush-hour and rain surcharges. Place the order, then open
   **Orders** (`/orders`) to track, edit or cancel it while the rules allow.
2. **Kitchen and shipper.** Sign in as `kitchen.td` and move the order through the kitchen states; sign in as a
   shipper to pick it up and deliver it. Only the allowed transitions are offered.
3. **UC2 – admin.** Sign in as the admin:
   - `/admin` – dashboard with KPIs, 14-day revenue and live hub load (refreshes every 15 s), heavy-rain switch;
   - `/admin/hubs` – create, edit and deactivate hubs, change capacity, see the current load;
   - `/admin/orders` – all orders: open one, assign a shipper or cancel it;
   - `/admin/reports/revenue` (R1) and `/admin/reports/utilization` (R2) – filters and CSV export;
   - `/admin/menu`, `/admin/vouchers`, `/admin/users` – menu, vouchers and accounts.

Two hubs show the capacity rules straight away: the demo data leaves Hub D1 full (92%, no new orders) and
Hub TD quiet (20%, 10% off).

**Hosted app.** The sign-in page of <https://saigonbite-g7.somee.com/> lists two public customer accounts
(one Local Customer, one Foreign Tourist). The admin, kitchen and shipper accounts of the hosted copy have private
passwords; every role can be tried on a local run with the accounts above. A free host may take a few seconds to
wake up on the first request.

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
the customer back to `ReturnUrl` and calls the IPN address `/checkout/vnpay/ipn` from the internet. It therefore
runs on the hosted app, not on `localhost`. Set all four `VnPay` keys in the host's configuration, or none of them.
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
| `A network-related or instance-specific error occurred while establishing a connection to SQL Server` | SQL Server is not running or the server name is wrong. Start the service (or `sqllocaldb start MSSQLLocalDB`) and check the `Server=` part (step 3). |
| `Login failed for user` / `CREATE DATABASE permission denied` | The account cannot create the database. Use an account with that right, or create an empty `SaigonBite` database and give the account `db_owner` on it. |
| `The certificate chain was issued by an authority that is not trusted` | Keep `TrustServerCertificate=True` in the connection string. |
| `Failed to bind to address http://127.0.0.1:5080: address already in use` | Another app uses the port: run with `--urls http://localhost:5081`. |
| The app stops at start with a VNPay options error | Only some `VnPay` keys are set. Set all four or remove all of them. |
| No demo accounts on the sign-in page | The list shows only in Development, or on a host where `Demo:PublicCustomerPassword` is set. The accounts still exist; use the table above. |
| Old data after changing code | The seed runs only on an empty database. Drop it (step 5) and start again. |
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
