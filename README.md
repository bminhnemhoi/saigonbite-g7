<p align="center"><img src="design/brand/logo-horizontal.png" alt="SaigonBite" width="420"></p>

# SaigonBite – cloud-kitchen food delivery hub

Team G7 · Introduction to Software Engineering · Sem01_2627 · Ton Duc Thang University
Instructor: Phạm Thái Kỳ Trung · **Technology tier: Tier 4**

SaigonBite is a delivery-only kitchen network in Ho Chi Minh City. One platform serves Local Customers (Vietnamese phone, MoMo, VNPay, cash) and Foreign Tourists (passport and email, Apple Pay, PayPal, cash). Prices react to kitchen load: a quiet kitchen gives 10% off, a full kitchen (≥ 90%) stops taking orders, and every price is calculated in the fixed BR10 order.

| | Owner | Scope |
|---|---|---|
| **UC1 Place and Manage Orders** | Lê Xuân Khánh (524H0055) | place, track, edit, cancel · pricing and payment module BR1–BR14 · Revenue Report R1 · Tier 4 (a) PayPal sandbox |
| **UC2 Manage Hubs & Capacity** | Ngô Bình Minh (524H0169) | hub CRUD and load · Hub Utilization Report R2 · accounts, menu, vouchers, heavy-rain flag · Tier 4 (b) Admin dashboard |
| Tier 4 (c) Playwright E2E tests | both | Local and Tourist orders, kitchen and shipper transitions, invalid transition, R1, R2 |

**Stack:** ASP.NET Core MVC (.NET 8) · Entity Framework Core Code First · SQL Server · Bootstrap 5 · PayPal Developer sandbox (Orders v2) · Chart.js · xUnit · Playwright for .NET.

## Links

| | |
|---|---|
| **Figma – clickable prototype** (three flows: Local customer, Foreign tourist with PayPal, Admin) | [Open in Present mode](https://www.figma.com/proto/ADppt5rvGp5uS6E7Bb8X7G/SaigonBite-%E2%80%93-Team-G7-%E2%80%93-Part-2-UI-UX?node-id=2-603&p=f&scaling=scale-down-width&content-scaling=fixed&page-id=2%3A104&starting-point-node-id=2%3A603&show-proto-sidebar=1) |
| **Figma – design file** (cover & design system, sketch → wireframe → mock-up, prototype) | [Open the file](https://www.figma.com/design/ADppt5rvGp5uS6E7Bb8X7G/SaigonBite-%E2%80%93-Team-G7-%E2%80%93-Part-2-UI-UX) |
| **Part 2 report v2.0** (design, architecture, UI/UX) | [docs/part2/TeamG7_Part2_Design.pdf](docs/part2/TeamG7_Part2_Design.pdf) |
| **Part 2 Design Review slides** | [docs/part2/TeamG7_Part2_Presentation.pptx](docs/part2/TeamG7_Part2_Presentation.pptx) |
| **Part 1 report v1.1** (Tier 4 revision: FR36, FR37, NFR7, Feedback Log) | [docs/part1/TeamG7_Part1_Report_v1.1_Tier4.pdf](docs/part1/TeamG7_Part1_Report_v1.1_Tier4.pdf) |
| **Landing page motion** (19 s recording) | [design/ui/out/landing_motion.mp4](design/ui/out/landing_motion.mp4) |

## Running the application (Part 3)

Requirements: .NET 8 SDK and SQL Server (Express, Developer or LocalDB). Microsoft Edge for the end-to-end tests.

```powershell
dotnet run --project src/SaigonBite.Web          # http://localhost:5080
```

On the first start the app applies the EF Core migrations to the database `SaigonBite` on `localhost`
(change `ConnectionStrings:SaigonBite` in `src/SaigonBite.Web/appsettings.json` for another server) and loads demo data:
5 hubs, 3 brands, the menu, delivery areas, 30 days of priced orders and one account per role.

| Role | Sign in with | Password |
|---|---|---|
| Local customer | `0912345678` | `Customer@2026` |
| Foreign tourist | `emma.wilson@example.com` | `Customer@2026` |
| System Admin | `admin@saigonbite.vn` | `Admin@2026` |
| Kitchen staff, Hub TD | `kitchen.td@saigonbite.vn` | `Staff@2026` |
| Shipper | `shipper.an@saigonbite.vn` | `Staff@2026` |

**PayPal sandbox (FR36).** Keys are never stored in Git. On each machine:

```powershell
cd src/SaigonBite.Web
dotnet user-secrets set "PayPal:ClientId" "<sandbox client id>"
dotnet user-secrets set "PayPal:Secret"   "<sandbox secret>"
```

Without keys, PayPal falls back to a clearly labelled simulated approval page.

**Tests.**

```powershell
dotnet test tests/SaigonBite.Tests                                   # 151 unit tests (EP/BVA, state machine, payments, UC1, UC2)
powershell -ExecutionPolicy Bypass -File tests/run-e2e.ps1           # 8 Playwright tests on a fresh SaigonBite_E2E database
```

`run-e2e.ps1` starts the app with the clock at 15:00 (outside rush hour) so the worked examples always total 205,000 and 269,000,
and keeps `e2e.trx`, `e2e.html`, Playwright traces and screenshots in `tests/e2e-results/`.

**Deployment.** `tools/deploy/publish.ps1 -ConnectionString "..."` builds a package for Windows/IIS hosting
(MonsterASP.NET, Somee, Azure App Service) with the connection string and PayPal keys set as environment variables in `web.config`.

The Part 3 demo runs at [saigonbite-g7.somee.com](https://saigonbite-g7.somee.com/) on Somee Free
(ASP.NET Core 8 / IIS and SQL Server 2022 Express). Create an empty SQL Server database for a new deployment
and set `ConnectionStrings__SaigonBite` to its connection string in the hosting configuration.
The first startup applies the EF Core migrations and seeds the demo data.
Set `Seed__AdminPassword`, `Seed__StaffPassword`, and `Seed__CustomerPassword` in the host configuration before the first startup
to give the seeded demo accounts private credentials. Keep the configured `web.config` outside Git.
To show the demo button on the hosted sign-in page, configure `Demo__PublicCustomerPassword` separately.
This password is displayed publicly and applies only to the two shared customer demo accounts.

## Repository layout

```
docs/part1/            Part 1: requirements report v1.0 and the Tier 4 revision v1.1
docs/part2/            Part 2 submission: report v2.0 (PDF), Design Review slides, readme.txt
design/brand/          logo (SVG/PNG), brand sheet
design/uml/out/        use case, sequence, state, class and ER diagrams (SVG + PNG)
design/architecture/   architecture, request pipeline and pricing pipeline (HTML + PNG)
design/ui/screens/     Bootstrap 5 prototype: landing page, sign-in, customer, kitchen, shipper, admin, reports
design/ui/out/         screenshots (desktop, 390 px mobile, wireframe, sketch), landing-page motion video
design/figma-plugin/   Figma development plugin that builds the whole Part 2 Figma file
design/credits/        credits for every photograph (Wikimedia Commons, free licences)
tools/                 generators for diagrams, screenshots, the Figma plugin, the report and the slides; deploy script
src/                   ASP.NET Core MVC solution: SaigonBite.Web, SaigonBite.Business, SaigonBite.Data (see src/README.md)
tests/                 SaigonBite.Tests (xUnit) and SaigonBite.E2E (Playwright), run-e2e.ps1
docs/part3/            Part 3 submission: report, slides, readme.txt
```

## Rebuilding the design artefacts

Requirements: Python 3.12 with Pillow, python-docx, openpyxl and Playwright; Microsoft Edge; Graphviz `dot`; Node.js; Microsoft Word and PowerPoint for the PDF exports.

```bash
python tools/diagrams/sequences.py design/uml/out          # sequence diagrams (SVG)
python tools/diagrams/ucdiag.py design/uml/out             # use case diagram (SVG)
python tools/diagrams/structural2.py design/uml/out        # class, state and ER diagrams (Graphviz)
python tools/diagrams/svg2png.py 2.5 design/uml/out/*.svg  # PNG renders of the SVG diagrams
python tools/ui/shoot.py design/ui                         # screenshots + prototype hot-spots
python tools/report/composites.py .                        # UI stage, phone and landing composites
python tools/figma/build_plugin.py .                       # Figma plugin bundle
python tools/finalize_part2.py --figma <file-url> --figma-proto <prototype-url>   # report + slides PDF, zip
```

The Figma file is created by importing `design/figma-plugin/manifest.json` in Figma Desktop (Plugins → Development → Import plugin from manifest) and running it once. The file has three pages, the maximum on the free Starter plan.

## Image credits

Food and city photographs come from Wikimedia Commons under CC0, CC BY and CC BY-SA licences; the full list with authors and sources is in [design/credits/IMAGE_CREDITS.md](design/credits/IMAGE_CREDITS.md). Payment provider logos are public-domain text logos used only to label payment buttons; they remain trademarks of their owners.
