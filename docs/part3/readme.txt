SaigonBite – Team G7 – Part 3: Implementation, Testing & Product Demo
Introduction to Software Engineering – Sem01_2627 – Instructor: Pham Thai Ky Trung
Technology tier: Tier 4 – ASP.NET Core MVC (.NET 8) + Entity Framework Core 8 Code First + SQL Server + Bootstrap 5
  (a) live payment gateway: VNPay Sandbox (the PayPal Orders v2 client is kept with a simulated approval page)
  (b) interactive admin dashboard   (c) Playwright end-to-end tests

------------------------------------------------------------------------
SOURCE CODE (official submission)
------------------------------------------------------------------------
GitHub repository:  https://github.com/bminhnemhoi/saigonbite-g7
Release tag:        v1.0.0 (commit 85c0348) – https://github.com/bminhnemhoi/saigonbite-g7/releases/tag/v1.0.0
                    The hosted app runs this commit. Later commits on main add only documentation and the scripts
                    that build the report; src and tests are identical to the tag.
Backup:             G7_PART3_SOURCE_v1.0.0.zip in this folder – the source of the tag (src, tests, tools, docs/part3, CI)
Collaborators:      bminhnemhoi (524H0169), khanhle1406 (524H0055)

------------------------------------------------------------------------
DEPLOYED APP
------------------------------------------------------------------------
https://saigonbite-g7.somee.com/
Somee Free hosting (Windows, IIS, ASP.NET Core 8, SQL Server 2022 Express). A free host can sleep for a few
seconds on the first request or expire after the course; the video SaigonBite_Part3_Demo.mp4 and the tagged
repository are the permanent evidence.

Accounts on the hosted app:
  Two public customer accounts (one Local Customer, one Foreign Tourist) are listed on the sign-in page under
  "Xem tài khoản demo / View demo accounts", so both customer journeys can be tried on the hosted copy.
  The seeded admin, kitchen and shipper accounts of the hosted copy have private passwords that are not in the
  repository; every role can be tried with the seeded accounts of a local run (below) and is shown in the video.

Payments on the hosted app:
  VNPay  – live VNPay Sandbox for Local Customers. On the VNPay test page choose the domestic card, bank NCB,
           card 9704198526191432198, name NGUYEN VAN A, date 07/15, OTP 123456 (VNPay's published sandbox card).
           The payment becomes Paid when VNPay's signed IPN arrives; refresh the order page if it still shows
           "Chờ VNPay xác nhận".
  PayPal – simulated approval page, clearly labelled (no PayPal sandbox keys; see report section 3.2).

------------------------------------------------------------------------
CLONE, DATABASE SETUP AND RUNNING LOCALLY
------------------------------------------------------------------------
The full guide, with macOS/Linux notes and a troubleshooting table, is README.md in the repository.

1. Install
     .NET 8 SDK                 check: dotnet --list-sdks          (a line starting with 8.0)
     SQL Server 2019 or 2022    Express, Developer or LocalDB; Windows sign-in is the default
     Git                        check: git --version
     Microsoft Edge             only for the end-to-end tests
   No SQL script and no "dotnet ef" command are needed.

2. Clone
     git clone https://github.com/bminhnemhoi/saigonbite-g7.git
     cd saigonbite-g7
     git checkout v1.0.0                       (optional: src and tests on main are identical to the tag)

3. Connection string
   The default in src/SaigonBite.Web/appsettings.json is
     Server=localhost;Database=SaigonBite;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
   Keep it for a default SQL Server instance. Otherwise set ConnectionStrings__SaigonBite in the same window
   before running, changing only the Server part:
     SQL Server Express   $env:ConnectionStrings__SaigonBite = "Server=localhost\SQLEXPRESS;Database=SaigonBite;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
     LocalDB              $env:ConnectionStrings__SaigonBite = "Server=(localdb)\MSSQLLocalDB;Database=SaigonBite;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
     SQL login            ...;User Id=<login>;Password=<password>;...   instead of Trusted_Connection=True
   (PowerShell syntax; in cmd use: set ConnectionStrings__SaigonBite=Server=...)
   The account must be allowed to create the database SaigonBite.

4. Build and run
     dotnet build SaigonBite.sln
     dotnet run --project src/SaigonBite.Web
   Open http://localhost:5080 (Visual Studio: open SaigonBite.sln, start SaigonBite.Web with F5).
   On the first start the app applies the EF Core migration (16 tables) and loads the demo data: 5 hubs
   (Hub GV inactive), 3 brands with their menus, 6 delivery areas with stored distances, vouchers, one account
   per role and 30 days of priced orders for the reports. Later starts keep the data.
   To start again with fresh data, drop the database and run again:
     sqlcmd -S localhost -E -C -Q "ALTER DATABASE [SaigonBite] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [SaigonBite];"

5. Local demo accounts (also listed on the sign-in page under "Xem tài khoản demo / View demo accounts")
     Admin              admin@saigonbite.vn          Admin@2026      /admin
     Kitchen staff TD   kitchen.td@saigonbite.vn     Staff@2026      /kitchen   (also kitchen.d1, kitchen.bt, kitchen.q7)
     Shippers           shipper.an@saigonbite.vn     Staff@2026      /shipper   (also shipper.binh, shipper.cuong)
     Local customer     0912345678                   Customer@2026   /
     Foreign tourist    emma.wilson@example.com      Customer@2026   /          (tab "Tourist" on the sign-in page)
   Use a separate browser profile or a private window for each role.
   Prices have a 20% rush-hour surcharge on the delivery fee from 11:00 to 13:00 and 17:30 to 19:30 (BR4).
   For the totals of the report's worked examples, start the clock at 15:00 before running:
     $env:Clock__StartVietnamTime = (Get-Date).ToString("yyyy-MM-dd") + "T15:00:00"

6. Payment gateways (optional; without keys both use a clearly labelled simulation). Keys are never stored in Git.
     VNPay Sandbox: VnPay__TmnCode, VnPay__HashSecret, VnPay__ReturnUrl (HTTPS) and VnPay__RefundIpAddress, all four
                    or none. VNPay must reach the app over public HTTPS, so the live sandbox runs on the hosted app
                    (docs/part3/VNPAY_SANDBOX.md).
     PayPal:        dotnet user-secrets set "PayPal:ClientId" "<Client ID>" --project src/SaigonBite.Web
                    dotnet user-secrets set "PayPal:Secret"   "<Secret>"    --project src/SaigonBite.Web

7. Tests
     dotnet test tests/SaigonBite.Tests                                  160 unit tests (xUnit, in-memory SQLite;
                                                                         SQL Server not needed)
     powershell -ExecutionPolicy Bypass -File tests/run-e2e.ps1          8 Playwright tests: resets the database
                                                                         SaigonBite_E2E on localhost, starts the app
                                                                         on port 5090 at 15:00 and runs headless Edge;
                                                                         results in tests/e2e-results/
   GitHub Actions runs both on every push: https://github.com/bminhnemhoi/saigonbite-g7/actions/workflows/part3.yml

------------------------------------------------------------------------
USE CASE OWNERSHIP
------------------------------------------------------------------------
UC1  Place and Manage Orders (full CRUD)       Owner: Le Xuan Khanh – 524H0055
     also: pricing and payment module BR1–BR14, Manage Deliveries (F), Revenue report R1,
           Tier 4 (a) VNPay Sandbox gateway, Change Request (ZaloPay), GitHub Actions, Somee deployment
UC2  Manage Hubs & Capacity (full CRUD)        Owner: Ngo Binh Minh – 524H0169
     also: accounts (E), menu & brands (A), vouchers (C), heavy-rain flag, Hub Utilization report R2,
           Tier 4 (b) admin dashboard, Playwright harness
Tier 4 (c) Playwright end-to-end tests: both members
How Git records the UC1 commits (author and committer) is explained in report section 3.1.

------------------------------------------------------------------------
FILES IN THIS SUBMISSION
------------------------------------------------------------------------
TeamG7_Part3_Report.pdf                   Report with bookmarks: implementation overview and Git evidence,
                                          design vs Part 2, Change Request Impact Note (one page), QA report
                                          (test plan, EP/BVA, invalid transitions, evidence, Playwright code
                                          and logs), RTM, deployment, Contribution Statement, AI usage log
TeamG7_Part3_Contribution_Statement.pdf   One page, signed by both members
TeamG7_Part3_Presentation.pptx            Slides for the live demo (speaker notes in Vietnamese)
TeamG7_Part3_Appendix.pdf                 Generative AI usage log (Section 7 of the specification)
G7_SE_Sem01_2627_Team_Workbook.xlsx       Team Workbook, Part 3 state (test cases, state tests, RTM, Change Request)
SaigonBite_Part3_Demo.mp4                 Screen recording of the full demo with captions
G7_PART3_SOURCE_v1.0.0.zip                Backup copy of the source at tag v1.0.0
readme.txt                                This file
