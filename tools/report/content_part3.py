"""Text and tables of the Part 3 report (Implementation, Testing & Product Demo). Used by build_part3.py."""

REPO = "https://github.com/bminhnemhoi/saigonbite-g7"
RELEASE = "v1.1.0"

COVER_PART = "Final Report – Parts 1, 2 and 3"

ABSTRACT = (
    "Part 3 delivers SaigonBite as a working ASP.NET Core MVC application at Tier 4: EF Core Code First on SQL Server, a Bootstrap 5 "
    "interface in English and Vietnamese, and the three Tier 4 extensions – a live payment gateway (VNPay Sandbox on the hosted app, "
    "with the PayPal Orders v2 client kept behind a labelled simulated approval), an interactive admin dashboard and a Playwright "
    "end-to-end suite. Lê Xuân Khánh (524H0055) owns UC1 Place and Manage Orders together with the shared pricing and payment module "
    "and report R1; Ngô Bình Minh (524H0169) owns UC2 Manage Hubs & Capacity, the dashboard and report R2. "
    "Every pricing rule lives in one business-layer service. {UNIT} xUnit tests pass, among them the 60 cases of the Team Workbook "
    "(51 boundary-value cases) and 15 invalid order-state transitions; {E2E} Playwright tests and 4 browser checks pass as well. The Change "
    "Request (a new payment method) was absorbed by adding one class and one registration line; no existing payment class was edited.")

P3_INTRO = (
    "This part describes the system as it was built and tested. Section 3.1 shows where each use case lives in the code and in Git; "
    "3.2 compares the final design with Part 2; 3.3 is the Change Request note; 3.4 is the QA report; 3.5 is the traceability matrix; "
    "3.6 covers deployment and the demo. Every table and figure names its owner when it belongs to one use case: UC1 and Tier 4 (a) are "
    "524H0055's, UC2 and Tier 4 (b) are 524H0169's, Tier 4 (c) is shared.")

# Complete CRUD of the two main use cases: (operation, UC1, UC2, tests)
CRUD_ROWS = [
    ("Create",
     "POST /checkout/place → OrderService.PlaceAsync: price with PricingService, check BR8 again, pay through the chosen strategy, "
     "save order, lines, snapshot, payment and the first history row in one transaction",
     "POST /admin/hubs/new → HubService.CreateAsync: capacity > 0 (FR5), at least one active brand, distances to the delivery areas",
     "T-53, OS-01, OS-02, E2E-01, E2E-02 | H-04, H-05, H-06, E2E-08"),
    ("Read",
     "GET /orders and /orders/{id} → OrderService.ListForCustomerAsync, GetAsync (own orders only, FR35); kitchen board and shipper queue",
     "GET /admin/hubs → HubService.ListAsync with live load; GET /hubs → HubLoadService.HubsForAreaAsync (bands, distance, A-04)",
     "T-56, E2E-03 | H-01, H-02, H-03, E2E-07"),
    ("Update",
     "GET/POST /orders/{id}/edit → OrderService.EditAsync: only while Placed, re-priced with the stored snapshot (BR17), COD limit (A-08)",
     "POST /admin/hubs/{id} → HubService.UpdateAsync: new capacity used at once by the load rules",
     "T-52, OS-04 | H-07, E2E-08"),
    ("Delete",
     "POST /orders/{id}/cancel → OrderService.CancelAsync: while Placed or Confirmed (BR16), full refund of online payments (FR23)",
     "POST /admin/hubs/{id}/deactivate → HubService.DeactivateAsync: soft-delete, refused while the hub has active orders (A-07)",
     "OS-05, OS-06, E2E-05 | H-08, H-09, E2E-08"),
]

# The two main use cases as they run in the built system: main flow, then alternate and exception flows
UC_FLOWS = [
    ("UC1 Place and Manage Orders – main flow (Local Customer or Foreign Tourist, owner 524H0055)", [
        ("1.", "The customer signs in and picks a delivery area. /hubs lists the hubs that deliver there (8.0 km, BR2) with their "
               "load band; a hub at 90 % or more cannot be opened (BR8)."),
        ("2.", "On the menu only available items can be added (BR12). The cart is kept in the session."),
        ("3.", "The checkout asks PricingService.Quote for every price line in the BR10 order – subtotal S, Quiet Kitchen Q, voucher V, "
               "delivery D, peak R1, rain R2 – and rounds the total once (BR11). The payment list comes from the resolver for this "
               "customer type (BR13); COD is not allowed above 1,000,000 ₫ (BR14)."),
        ("4.", "Place order: OrderService.PlaceAsync checks BR8 again, pays through the chosen strategy and saves the order, its "
               "lines, the price snapshot, the payment and the first history row in one transaction. The status is Placed."),
        ("5.", "The customer follows the order on /orders/{id}. While it is Placed they can edit it, re-priced from the snapshot "
               "(BR17); while it is Placed or Confirmed they can cancel it, and an online payment is refunded in full (BR16, FR23)."),
    ]),
    ("UC1 – alternate and exception flows", [
        ("A1", "The hub reached 90 % between the menu and the order: the order is refused and nothing is stored (OS-01)."),
        ("A2", "The voucher is expired, used up or below its minimum subtotal: the order is priced without it and the reason is "
               "shown in the customer's language (BR9, M-02)."),
        ("A3", "The subtotal is below 50,000 ₫: refused (BR1, T-01)."),
        ("A4", "A PayPal approval or a VNPay payment result is still pending: the kitchen cannot confirm the order (SM-05). A buyer "
               "who cancels on the PayPal page gets the order cancelled and is not charged."),
        ("A5", "The customer tries to cancel after cooking started: OrderStateMachine refuses it, also from a stale browser page "
               "(BR16, OS-06, E2E-05)."),
    ]),
    ("UC2 Manage Hubs & Capacity – main flow (System Admin, owner 524H0169)", [
        ("1.", "/admin/hubs lists every hub with its capacity, the orders in Confirmed or Preparing, the load compared unrounded "
               "(A-06) and its band: Quiet below 30 % (BR7), Normal, Full from 90 % (BR8) (H-01, H-02)."),
        ("2.", "New hub: code, name, address, at least one brand and a capacity above zero (FR5). The distances to the delivery "
               "areas are stored with it (H-04)."),
        ("3.", "Edit: a new capacity is used at once by the load rules, so lowering it can move a hub into Full (H-07)."),
        ("4.", "Deactivate is a soft-delete: the hub stays in the order history and in R2 but is no longer offered to customers "
               "(FR24, H-09). It can be reactivated."),
    ]),
    ("UC2 – alternate and exception flows", [
        ("A1", "A capacity of 0 or below, or no brand: the form shows the rule and nothing is saved (H-05, H-06)."),
        ("A2", "Deactivating a hub that still has active orders is refused (A-07, H-08)."),
        ("A3", "When a hub is full, customers are offered the other hubs in range (A-04, H-03)."),
        ("", "E2E-08 runs create, edit, the refused deactivation of the busy Hub D1 and a soft-delete in a real browser."),
    ]),
]
# Tier 4 parts: (part, owner, where in the code, evidence)
TIER4_ROWS = [
    ("(a) Live payment gateway: VNPay Sandbox (FR36)", "524H0055",
     "Payments/VnPay/VnPaySandbox.cs (HMAC-SHA512 signed payment URL, signed IPN, refund API) and VnPayCheckoutStrategy.cs; "
     "VnPayController (return URL, IPN); keys only in the host's settings. The PayPal Orders v2 client (PayPalClient, "
     "PayPalSandboxStrategy) is kept; without PayPal keys its approval page is simulated and labelled as such",
     "VP-01…VP-04, PS-04, OS-03, SM-05, E2E-02, E2E-10; VNPay Sandbox payment with signed IPN on the first hosted copy (3.4.5)"),
    ("(b) Interactive admin dashboard (FR37)", "524H0169",
     "Reports/DashboardService.cs reusing the R1 and R2 services; AdminDashboardController with a live endpoint refreshed every 15 s; "
     "Chart.js; date and hub filters; heavy-rain switch",
     "E2E-06, E2E-07 (dashboard equals R1 and R2)"),
    ("(c) Playwright end-to-end tests (NFR7)", "shared",
     "tests/SaigonBite.E2E ({E2E} tests, Microsoft Edge headless); tests/run-e2e.ps1; GitHub Actions workflow part3.yml runs them on "
     "every push to main",
     "E2E-01…E2E-11: TRX, HTML log, traces and screenshots (3.4.5)"),
]

OVERVIEW_ROWS = [
    ("Chosen tier and stack", "Tier 4 (approved at Presentation 1). ASP.NET Core MVC on .NET 8, Entity Framework Core 8 Code First, SQL Server 2022, "
                              "Bootstrap 5.3, Chart.js 4, xUnit, Playwright for .NET. Tier 4 extras: live payment gateway – VNPay Sandbox, "
                              "PayPal Orders v2 client with simulated approval (FR36), interactive admin dashboard (FR37), Playwright "
                              "end-to-end tests (NFR7)."),
    ("GitHub repository link", REPO),
    ("Tagged release (name and date)", f"{RELEASE} – 5 December 2026 (GitHub Releases, commit 9f8696e); the same commit runs on the Azure app. v1.0.0 (29 November 2026) "
    "was the Part 3 release shown at the live demo. The source .zip of the tag is attached as a backup."),
    ("Deployed app link or executable path", "{DEPLOY}"),
    ("Where the 3-Tier or MVC layers are in the code",
     "src/SaigonBite.Web – Presentation: controllers, Razor views, view models, authentication and the EN/VI switch.\n"
     "src/SaigonBite.Business – Business: PricingService, OrderStateMachine, payment strategies, OrderService (UC1), "
     "HubService and HubLoadService (UC2), reports, accounts.\n"
     "src/SaigonBite.Data – Data: SaigonBiteDbContext, entities, EF Core migrations.\n"
     "Controllers call services through interfaces registered in the DI container; no controller or view computes a price or changes an order status."),
]

COMMIT_ROWS = [
    ("Lê Xuân Khánh (524H0055)", "{K_COMMITS}", "UC1 Place and Manage Orders; pricing and payment module (BR1–BR14); Manage Deliveries (F); R1",
     "Review, test run and commit of the UC1 increments (PricingService, OrderStateMachine, payment strategies, OrderService, checkout, "
     "tracking, edit, cancel, kitchen and shipper, R1, E2E-01…05, Change Request); then R1 rounding fix (R1-01), VNPay Sandbox gateway "
     "(Tier 4a), the UI pass of both customer journeys, GitHub Actions, Somee deployment, release v1.0.0; after the live demo the grading "
     "page with role switching (E2E-09…11), the interface audit of customer and staff screens, the Azure deployment, release v1.1.0 "
     "and the narrated demo video"),
    ("Ngô Bình Minh (524H0169)", "{M_COMMITS}", "UC2 Manage Hubs & Capacity; accounts (E), menu & brands (A), vouchers (C), heavy-rain flag; R2",
     "Solution and data model, migrations, design system and layouts, AccountService (BR18, A-03), HubLoadService and HubService, admin hubs, "
     "catalogue and users, R2, DashboardService (Tier 4b), catalogue seeder, Playwright harness and E2E-06…08; the report and "
     "test-evidence builders, the Part 3 report and the consolidated Final report"),
]

PROCESS = [
    ("How the code was built. ",
     "The application was built in increments that follow the commit history: (1) the solution, the EF Core model and the first migration; "
     "(2) the Part 2 design system and layouts; (3) accounts and the demo catalogue; (4) UC2 – hub load, the hub list and hub CRUD; "
     "(5) the admin catalogue, R2 and the Tier 4 dashboard; (6) PricingService, the state machine and the payment strategies, each followed "
     "by its tests; (7) UC1 – checkout, tracking, edit, cancel, kitchen and shipper; (8) R1 and the end-to-end tests; (9) the Change Request; "
     "(10) after the first release candidate: the R1 rounding fix, the UI pass of both customer journeys and the VNPay Sandbox gateway "
     "(release v1.0.0, live demo on 30 November); (11) after the live demo: a grading page that lets a visitor follow one order through "
     "every role, an audit of the customer and staff screens in both languages and at phone width, and the move to Azure (release v1.1.0). "
     "Each increment was built, tested with `dotnet test` and checked in the browser before the next one."),
    ("Roles in Git. ",
     "Git records who wrote a change (author) and who put it on main (committer), and Table 3.2 counts authors. The UC1 increments "
     "were prepared as a series of patches in 524H0169's working copy, with the AI assistance declared in the Appendix; 524H0055, who "
     "owns UC1, ran the tests and applied the patches to main, so those commits show 524H0169 as author and 524H0055 as "
     "committer. We kept this history as it is rather than rewrite it, so it shows each role. The later UC1 work – the R1 "
     "fix, the VNPay gateway, the UI pass, CI and the deployment – was authored and committed by 524H0055. The branch "
     "feature/uc1-orders keeps 524H0055's first UC1 prototype (pull request #1)."),
    ("Running the system. ",
     "`dotnet run --project src/SaigonBite.Web` applies the migrations and loads demo data (5 hubs, 3 brands, the menu, delivery areas, "
     "30 days of priced orders and one account per role). VNPay and PayPal keys are host settings or user secrets on each machine and "
     "never stored in Git; without them both gateways fall back to a labelled simulation."),
]

DESIGN_INTRO = ("The final code follows the Part 2 design: the same three layers, the same services from the CRC cards, the Strategy pattern "
                "for payments and the transition table for orders. Table 3.5 lists every place where the implementation differs and why. "
                "Figure 3.3 is the payment design as built; Figures 3.4 and 3.5 are the ER diagram read from the live SQL Server database "
                "(INFORMATION_SCHEMA and sys.foreign_keys), so they show the schema the EF Core migration really creates: 16 tables, 18 foreign keys.")

DESIGN_ROWS = [
    ("Class structure",
     "Services behind interfaces as in the CRC cards (OrderService, PricingService, HubLoadService, OrderStateMachine, resolver, HubService, ReportService).",
     "Same services. Added: IApprovalPaymentStrategy (PayPal capture), Actor (who is calling), BusinessRuleException with the rule ID, "
     "Rules (thresholds shared by UC1 and UC2). ReportService split into RevenueReportService (R1) and HubUtilizationReportService (R2); "
     "DashboardService reuses both.",
     "Only PayPal needs a capture step, so it gets its own small interface instead of widening IPaymentStrategy (interface segregation). "
     "Each report has one owner and one test path. Every rejection shows the rule that caused it."),
    ("Database schema",
     "Users plus one profile table per customer type; distance stored or simulated.",
     "Users → Customers → LocalCustomerProfiles / TouristProfiles (EF Core table-per-type). DeliveryAreas and HubDistances store the "
     "hub-to-address distance. Price steps S…R2 are decimal(14,2); Total and prices stay decimal(12,0).",
     "EF Core TPT maps every class of the hierarchy, so the abstract Customer gets a table; it holds the verification fields shared by both "
     "types (A-03). Stored distances make 3.2 km and 2.4 km reproducible. T-34 needs V = 10,000.1 before rounding, so the steps keep two decimals."),
    ("Pricing logic",
     "PricingService with one private method per threshold, called in the BR10 order.",
     "One public static method per threshold, composed by Quote(). The BR8 gate is inside Quote(). An invalid voucher is returned as "
     "VoucherRejectedReason and the order is priced without it; a second voucher throws BR9.",
     "Tests reach each boundary directly (EP/BVA) and through Quote(). Alternate flow A2 says the order is priced without a refused voucher."),
    ("Payment Strategy",
     "IPaymentStrategy, five classes, PaymentStrategyResolver selecting by customer type (BR13).",
     "Same. Each strategy declares its Group; the resolver receives every registered strategy from DI and filters by Group. "
     "Checkout lists resolver.All, so a new method appears without editing the view's list. Later, VnPayCheckoutStrategy took the "
     "place of the simulated VNPay class in the DI registration: it calls VNPay Sandbox when the host has keys and otherwise uses the "
     "simulation.",
     "The Change Request was proven against this: ZaloPay needed one new class and one DI line (section 3.3). The live VNPay "
     "gateway was added the same way, with no change to the resolver or the other strategies."),
    ("Tier 4 (a) gateway",
     "PayPal Orders v2 sandbox for Foreign Tourists (FR36).",
     "VNPay Sandbox for Local Customers is the live gateway on the hosted app (signed payment URL, signed IPN, refund API). "
     "The PayPal client and strategy are in the code and tested; without PayPal keys the approval page is simulated and says so.",
     "Opening a PayPal developer account needs an SMS code that neither member's phone received, so no PayPal sandbox keys could be "
     "issued in time. VNPay's sandbox registration needs only an e-mail, and VNPay is a method Local Customers already use (BR13)."),
    ("Order state handling",
     "OrderStateMachine with the transition table of Section C; history row per move.",
     "Same table. Additions found while testing: a PayPal or VNPay order still waiting for its payment result cannot be confirmed by "
     "the kitchen or cancelled, and a system actor may cancel a Placed order whose PayPal approval was abandoned. RowVersion turns a "
     "double move into a clear message.",
     "The kitchen must never cook an order that is not paid yet (FR36). An abandoned approval must not stay Placed forever."),
    ("Authentication",
     "ASP.NET Core Identity (PBKDF2), [Authorize(Roles)].",
     "Identity's PasswordHasher (PBKDF2, salted) with cookie authentication and role claims; no Identity tables or UI.",
     "BR18 needs our own single user schema with type-specific profiles. Full Identity would add a second user model. The hash format and NFR4 are unchanged."),
    ("Soft-delete",
     "IsActive flags with global query filters; reports use IgnoreQueryFilters.",
     "IsActive / DeactivatedAtUtc flags with explicit filters in customer queries; admin screens and R2 read all rows.",
     "Admin pages and R2 need inactive hubs more often than not; explicit filters are easier to read and test than global ones."),
    ("Editing an order",
     "Edit while Placed, re-price from the snapshot, re-check BR1, BR12, BR14 (A-08).",
     "Same, with the A-08 method change for COD above 1,000,000. An order already captured online cannot be edited; the customer cancels for a full refund.",
     "Changing the amount after a capture would need partial refunds, which are outside the specification."),
    ("Bilingual interface (NFR3)",
     "EN/VI toggle on every screen.",
     "A Lang helper with both texts in the view (L[\"Chọn bếp\", \"Choose a hub\"]) and bilingual messages in BusinessRuleException.",
     "Two languages, every screen, a small team: the text stays next to the markup and no resource key can go missing."),
    ("Grading page and hosting (after Part 3)",
     "Not in the Part 2 design: each role signed in with its own account.",
     "/demo lists one button per role (local customer, tourist, kitchen, admin, shipper). With Grading:PublicRoles on, a button signs the "
     "visitor in as a seeded demo account and each order page links to the next role. Admin-only pages stay closed without a role "
     "(E2E-09). The app moved from Somee to Azure App Service with Azure SQL Database.",
     "Following one order through five roles needed five sign-ins in separate browser profiles. The grading page shows one order "
     "moving through the state machine in a few clicks. The settings are off by default and end at Grading:EndsUtc."),
    ("Testability",
     "IClock injected so tests can fix the time.",
     "FixedClock in unit tests and ShiftedClock for the end-to-end run (the day starts at 15:00).",
     "The worked examples (205,000 and 269,000) must not depend on the time the tests run."),
]

CR_ROWS = [
    ("Change Request (what was asked)",
     "{CR_TEXT}"),
    ("Classes added",
     "ZaloPayStrategy (src/SaigonBite.Business/Payments/ZaloPayStrategy.cs) – Group = Local, pays and refunds like the other wallets.\n"
     "ChangeRequestTests (tests/SaigonBite.Tests/Payments/ChangeRequestTests.cs) – CR-01…CR-04."),
    ("Classes modified",
     "PaymentMethod enum: one new value ZaloPay = 6 (stored as text, so no migration).\n"
     "OrderingRegistration: one line services.AddScoped<IPaymentStrategy, ZaloPayStrategy>().\n"
     "Lang (label \"Ví ZaloPay / ZaloPay e-wallet\"), Checkout/Index.cshtml (logo case), site.css (logo colour).\n"
     "None of these is a payment class."),
    ("Evidence that existing payment classes were not edited",
     "The Change Request is one commit, \"Change Request: add ZaloPay as a new payment strategy\". Its file list (git show --stat) is reproduced "
     "below: SimulatedStrategies.cs (MoMo, VNPay, Apple Pay, COD), PayPalSandboxStrategy.cs, PaymentContracts.cs and PaymentStrategyResolver.cs "
     "do not appear in it. CR-04 checks that the five existing strategies still resolve exactly as before, and the full suite ({UNIT} tests) passes."),
    ("Effort and lessons",
     "One commit: 2 new files (the 17-line strategy and its 4 tests) and 5 one-line or few-line edits, 68 lines added in "
     "total. The only edits outside the payment code were the method label and the checkout logo, because both live in the "
     "web layer. Lesson: keep the list of variants in one place – the DI container – and let the resolver and the checkout "
     "read it from there; then a new method costs one class and one registration line."),
]

EPBVA_ROWS = [
    ("BR1", "Minimum order subtotal", "S < 50,000 (reject); S ≥ 50,000 (accept)", "49,999 / 50,000 / 50,001", "T-01, T-02, T-03"),
    ("BR2", "Coverage distance", "d ≤ 8.0 km (accept); d > 8.0 km (reject)", "7.99 / 8.00 / 8.01 km", "T-04, T-05, T-06"),
    ("BR3", "Delivery fee bands", "d ≤ 2.0; 2.0 < d ≤ 5.0; 5.0 < d ≤ 8.0 (each extra started km)", "2.00, 2.01, 3.00, 3.01, 5.00, 5.01, 8.00 km",
     "T-07 … T-13"),
    ("BR4", "Rush-hour windows", "before / inside / after [11:00, 13:00) and [17:30, 19:30)", "10:59, 11:00, 12:59, 13:00, 17:29, 17:30, 19:29, 19:30",
     "T-14 … T-21"),
    ("BR6", "Free-delivery threshold", "S < 300,000 (D and R paid); S ≥ 300,000 (D and R waived, R2 kept)", "299,999 / 300,000 / 300,001", "T-22, T-23, T-24"),
    ("BR7", "Quiet Kitchen load threshold", "load < 30% (Q = 10% of S); load ≥ 30% (Q = 0)", "29% / 30% / 31%; 29.6% unrounded (A-06)",
     "T-25, T-26, T-27, BR7 A-06"),
    ("BR8", "Hub load protection", "load < 90% (accept); load ≥ 90% (refuse)", "89% / 89.5% / 90% / 91%; 89.66% unrounded",
     "T-28 … T-31, BR8 A-06, HubTests.Bands"),
    ("BR9", "Voucher cap and minimum subtotal", "S below / at / above the minimum; 10% under / at / above the 30,000 cap; FIXED above S − Q; "
     "inactive, expired, second voucher", "S = 99,999 / 100,000 / 100,001; S = 299,990 / 300,000 / 300,010; last valid day",
     "T-32 … T-37, T-54, T-55 (3 cases), BR9 A-05"),
    ("BR11", "Rounding to nearest 1,000", "raw below / at / above the half", "64,499 / 64,500 / 64,501", "T-38, T-39, T-40"),
    ("BR12", "Quantity per line and lines per order", "quantity 0 | 1–20 | 21; lines 0 | 1–30 | 31; available or not; brand of the hub or not",
     "0/1, 20/21 portions; 0/1, 30/31 lines", "T-41 … T-48, BR12 EP (2 cases)"),
    ("BR14", "COD limit", "total ≤ 1,000,000 (COD allowed); total > 1,000,000 (COD refused)", "999,000 / 1,000,000 / 1,001,000", "T-49, T-50, T-51"),
    ("BR18 / A-03", "Registration and verification code", "phone 10 digits with a valid prefix; passport 6–9 letters or digits; password ≥ 8; "
     "code expiry 5 min; 5 attempts", "9/10/11 digits, prefix 02/03/09; 5/6/9/10 characters; 7/8 characters; 5 min + 1 s; 5th wrong try",
     "AccountTests (6 + 6 + 2 + 2 cases)"),
]

STATE_ROWS = [
    ("S-01", "Delivered", "Preparing", "Kitchen Staff", "Rejected: Delivered is terminal"),
    ("S-02", "Cancelled", "Confirmed", "Kitchen Staff", "Rejected: Cancelled is terminal"),
    ("S-03", "Preparing", "Cancelled", "Customer", "Rejected: no cancellation after Preparing (BR16)"),
    ("S-04", "Ready", "Delivered", "Shipper", "Rejected: must pass Out for Delivery"),
    ("S-05", "Placed", "Ready", "Kitchen Staff", "Rejected: must pass Confirmed and Preparing"),
    ("S-06", "Placed", "Preparing", "Kitchen Staff", "Rejected: must be Confirmed first"),
    ("S-07", "Confirmed", "Ready", "Kitchen Staff", "Rejected: must pass Preparing"),
    ("S-08", "Out for Delivery", "Cancelled", "Customer", "Rejected: no cancellation after Preparing"),
    ("S-09", "Failed", "Out for Delivery", "Shipper", "Rejected: Failed is terminal"),
    ("S-10", "Delivered", "Cancelled", "Customer", "Rejected: Delivered is terminal"),
    ("S-11", "Placed", "Confirmed", "Kitchen Staff (other hub)", "Rejected: only the order's hub"),
    ("S-12", "Confirmed", "Preparing", "Shipper", "Rejected: only Kitchen Staff"),
    ("S-13", "Placed", "Cancelled", "Kitchen Staff, no reason", "Rejected: a reason is required (BR16)"),
    ("S-14", "Preparing", "Out for Delivery", "Shipper", "Rejected: must pass Ready"),
    ("S-15", "Confirmed", "Cancelled", "Kitchen Staff", "Rejected: only Customer or Admin"),
    ("T-57", "Ready", "Out for Delivery", "Shipper not assigned", "Rejected: only the assigned shipper (A-01)"),
    ("T-58", "Out for Delivery", "Delivered", "Shipper, COD not confirmed", "Rejected until the cash is confirmed (BR14)"),
    ("E2E-05", "Preparing", "Cancelled", "Customer (stale button in the browser)", "Rejected by the server; flash shows BR15"),
]

# RTM: (ID, short requirement, use case, design element, code component, tests)
RTM = [
    ("FR1", "One schema for both customer types", "E (accounts)", "Class diagram 2.8; ERD (TPT)", "Entities/Users.cs; SaigonBiteDbContext (UseTptMappingStrategy)", "AC-04"),
    ("FR2", "Unique identifier, password ≥ 8, salted hash", "E", "AccountService (CRC)", "AccountService.Register*; PasswordHasher", "AC-03, AC-04, AC-05"),
    ("FR3", "Local registration by Vietnamese mobile number", "E", "AccountService", "AccountService.VietnamesePhone; verification code", "AC-01, AC-05, AC-06, AC-07"),
    ("FR4", "Tourist registration by passport, nationality, e-mail", "E", "AccountService", "AccountService.RegisterTouristAsync", "AC-02, AC-04"),
    ("FR5", "Hub CRUD with capacity and brands", "UC2", "HubService (CRC); sequence 2.5, 2.6", "HubService; AdminHubsController; Views/Admin/Hubs", "H-04, H-05, H-06, H-07, E2E-08"),
    ("FR6", "Hub load = (Confirmed + Preparing) ÷ capacity", "UC2", "HubLoadService (CRC)", "HubLoadService.Compute, GetAsync", "H-01, H-02, E2E-07"),
    ("FR7", "Refuse new orders from 90 % load (unrounded)", "UC1, UC2", "Pricing gate BR8; A-04", "PricingService.ValidateHubLoad; HubLoadService.AlternativesAsync", "T-28…T-31, PR-02, OS-01, H-03"),
    ("FR8", "Lines 1–20 portions, 1–30 lines, available, brand of the hub", "UC1", "Pricing gate BR12", "PricingService.ValidateLines; CartController", "T-41…T-48, PR-04, PR-05"),
    ("FR9", "Minimum subtotal 50,000", "UC1", "Pricing gate BR1", "PricingService.ValidateMinimumOrder", "T-01…T-03"),
    ("FR10", "Delivery distance ≤ 8.0 km", "UC1", "Pricing gate BR2", "PricingService.ValidateDistance; HubOption.InRange", "T-04…T-06"),
    ("FR11", "Delivery fee bands", "UC1", "Pricing step D (BR3)", "PricingService.DeliveryFee", "T-07…T-13"),
    ("FR12", "Rush-hour surcharge 20 % of D", "UC1", "Pricing step R (BR4)", "PricingService.IsRushHour, RushHourSurcharge", "T-14…T-21"),
    ("FR13", "Heavy-rain surcharge 10,000 from the snapshot", "UC1", "Pricing step R2 (BR5, BR17)", "PricingService.RainSurcharge; SettingsService", "T-52, E2E-02"),
    ("FR14", "Free delivery from 300,000", "UC1", "Pricing rule BR6", "PricingService.IsFreeDelivery", "T-22…T-24, E2E-02"),
    ("FR15", "Quiet Kitchen 10 % below 30 % load", "UC1, UC2", "Pricing step Q (BR7)", "PricingService.QuietKitchenDiscount", "T-25…T-27, PR-01, E2E-01"),
    ("FR16", "One valid voucher on S − Q, with its cap", "UC1, C", "Pricing step V (BR9)", "PricingService.VoucherProblemText, VoucherDiscount", "T-32…T-37, T-54, T-55, PR-03, M-02"),
    ("FR17", "BR10 order, rounded once (BR11)", "UC1", "Pricing pipeline (Figure 2.16)", "PricingService.Quote, RoundTotal", "T-38…T-40, T-53, PR-06, E2E-01"),
    ("FR18", "Payment methods by customer group", "UC1", "Strategy pattern (Figure 3.3)", "IPaymentStrategy, strategies, PaymentStrategyResolver", "T-59, T-60, PS-01, PS-02"),
    ("FR19", "COD up to 1,000,000; cash confirmed before Delivered", "UC1, F", "Resolver; state guard", "PaymentStrategyResolver; OrderStateMachine; ConfirmCashAsync", "T-49…T-51, T-58, PS-03, SM-02, E2E-04"),
    ("FR20", "Order lifecycle of Section C in the business layer", "UC1, F", "State diagram 2.7", "OrderStateMachine (transition table)", "SM-01…SM-07, S-01…S-15, T-57, E2E-03, E2E-05, E2E-09"),
    ("FR21", "Edit while Placed, re-priced from the snapshot", "UC1", "Sequence 2.3; BR17", "OrderService.EditAsync; OrdersController.Edit", "T-52, OS-04"),
    ("FR22", "Cancel while Placed or Confirmed; kitchen rejects with a reason", "UC1, F", "State diagram 2.7", "OrderService.CancelAsync; OrderStateMachine", "OS-05, OS-06, S-03, S-13, S-15, E2E-05"),
    ("FR23", "Full refund of a cancelled online payment", "UC1", "Strategy RefundAsync", "OrderService.SettleAfterStopAsync; strategies", "OS-05, PS-05, E2E-10"),
    ("FR24", "Soft-delete of data referenced by orders", "UC2, A, C, E", "Database notes 2.4.3", "IsActive flags; HubService.DeactivateAsync", "H-08, H-09, E2E-08, M-03"),
    ("FR25", "Report R1 Revenue", "UC1", "ReportService (CRC)", "RevenueReportService; RevenueReportController", "R1-01, E2E-06"),
    ("FR26", "Report R2 Hub Utilization", "UC2", "ReportService (CRC)", "HubUtilizationReportService; UtilizationReportController", "E2E-07"),
    ("FR27", "Customer lists and tracks own orders", "UC1", "Tracking screen 2.23", "OrdersController.Index, Details", "T-56, E2E-01, E2E-03, E2E-04, E2E-09"),
    ("FR28", "Brands and their assignment to hubs", "A, UC2", "CatalogService; HubService", "CatalogService.SetBrandActiveAsync; HubInput.BrandIds", "H-06, PR-05"),
    ("FR29", "Menu items with price and availability", "A", "CatalogService", "CatalogService.UpdateMenuItemAsync; AdminCatalogController", "PR-04, M-01"),
    ("FR30", "Vouchers: create, edit, deactivate", "C", "CatalogService", "CatalogService.SaveVoucherAsync", "T-55, M-02"),
    ("FR31", "User accounts and the kitchen staff's hub", "E", "AccountService", "AccountService.SetActiveAsync; User.HubId", "M-03, S-11"),
    ("FR32", "Heavy-rain flag for new orders", "System", "SettingsService", "SettingsService; AdminDashboardController.Rain", "T-52, E2E-02"),
    ("FR33", "Admin assigns an available shipper (A-01)", "F", "State guard (assigned shipper)", "OrderService.AssignShipperAsync", "T-57, OS-07, E2E-04"),
    ("FR34", "Delivery address with a stored distance", "UC1", "ERD: DeliveryAreas, HubDistances", "HubDistance; Order.DeliveryAddress, DistanceKm", "T-53, E2E-01"),
    ("FR35", "Each actor sees and changes only what they may", "UC1, F", "Architecture 2.14 (security)", "OrderService.EnsureCanSee; [Authorize(Roles)]", "T-56, SM-04, E2E-09"),
    ("FR36", "Live sandbox payment gateway (Tier 4 a)", "UC1", "Sequence 2.4; Figure 3.3", "VnPaySandbox; VnPayCheckoutStrategy; VnPayController; PayPalClient; PayPalSandboxStrategy; CheckoutController", "VP-01…VP-04, PS-04, OS-03, SM-05, E2E-02"),
    ("FR37", "Interactive admin dashboard (Tier 4 b)", "UC2", "Dashboard screen 2.26", "DashboardService; AdminDashboardController", "E2E-06, E2E-07"),
    ("NFR1", "30-line price in under 1.5 s", "UC1", "PricingService in memory", "PricingService", "PR-07"),
    ("NFR2", "MVC layers; pricing in one service; Strategy", "All", "Architecture 2.14; Figure 3.1", "Three projects; PricingService; strategies", "PS-06, CR-01…CR-04"),
    ("NFR3", "Responsive Bootstrap; EN / VI on every screen", "All", "UI 2.6", "Lang; layouts; site.css", "M-04, M-02, E2E-11"),
    ("NFR4", "Hashed passwords; access by role", "All", "Architecture 2.14", "PasswordHasher; cookie roles; EnsureCanSee", "AC-04, T-56"),
    ("NFR5", "Atomic operations; no partial order", "UC1, F", "Sequence 2.3 (transaction)", "OrderService transactions; Order.RowVersion", "OS-01, OS-02"),
    ("NFR6", "History row for every status change", "UC1, F", "State machine", "OrderStateMachine.Append; OrderStatusHistory", "SM-01, SM-03, OS-07"),
    ("NFR7", "Playwright end-to-end tests (Tier 4 c)", "All", "Test design 3.4.5", "tests/SaigonBite.E2E; tests/run-e2e.ps1; part3.yml", "E2E-01…E2E-11"),
]

REFERENCES = [
    "1. Phạm Thái Kỳ Trung, Introduction to Software Engineering – SaigonBite case study, final project requirements and report template, TDTU, Sem01_2627.",
    "2. Microsoft, ASP.NET Core MVC documentation, learn.microsoft.com/aspnet/core, accessed November 2026.",
    "3. Microsoft, Entity Framework Core – inheritance (table-per-type), owned entities, concurrency tokens, learn.microsoft.com/ef/core, accessed November 2026.",
    "4. Microsoft, ASP.NET Core Identity PasswordHasher and cookie authentication, learn.microsoft.com, accessed November 2026.",
    "5. PayPal, Orders v2 API and sandbox testing, developer.paypal.com/docs/api/orders/v2, accessed November 2026.",
    "6. Microsoft, Playwright for .NET, playwright.dev/dotnet, accessed November 2026.",
    "7. xUnit.net documentation, xunit.net, accessed November 2026.",
    "8. E. Gamma, R. Helm, R. Johnson and J. Vlissides, Design Patterns: Elements of Reusable Object-Oriented Software, Addison-Wesley, 1994 (Strategy).",
    "9. G. J. Myers, C. Sandler and T. Badgett, The Art of Software Testing, 3rd ed., Wiley, 2011 (equivalence partitioning, boundary value analysis).",
    "10. VNPAY, Sandbox API documentation – payment (pay), return URL and IPN, query and refund, sandbox.vnpayment.vn/apis/docs, accessed November 2026.",
    "11. Microsoft, Azure App Service and Azure SQL Database documentation, learn.microsoft.com/azure, accessed December 2026.",
]

# Tests written without an ID in their name; the report and the workbook trace them through these IDs.
TEST_ALIASES = {
    "NotificationRejectsChangedAmount": "VP-01",
    "RefundDistinguishesAcceptedAndFinished": "VP-02",
    "VnPayNotificationSettlesExactlyOnce": "VP-03",
    "CancelSandboxOrderWithUnavailableRefund": "VP-04",
}

CONTRIB_ROWS = [
    ("Lê Xuân Khánh (524H0055)", "UC1 Place and Manage Orders; pricing and payment module; Manage Deliveries (F); report R1; "
     "Tier 4 (a) payment gateway (VNPay Sandbox, PayPal client); Change Request",
     "PricingService, OrderStateMachine, payment strategies and resolver, VnPaySandbox and VnPayController, PayPalClient, OrderService, "
     "Cart/Checkout/Orders/Kitchen/Shipper controllers and views, RevenueReportService; tests T-01…T-60, S-01…S-15, R1-01, VP-01…VP-04, "
     "E2E-01…05, E2E-09…11; GitHub Actions, Somee and Azure deployments, grading page, releases v1.0.0 and v1.1.0, demo video; "
     "report sections 3.3, 3.4.1–3.4.3"),
    ("Ngô Bình Minh (524H0169)", "UC2 Manage Hubs & Capacity; accounts (E), menu & brands (A), vouchers (C), heavy-rain flag; report R2; Tier 4 (b) dashboard",
     "Solution and data model, migrations, layouts and design system, AccountService, HubLoadService, HubService, CatalogService, SettingsService, "
     "HubUtilizationReportService, DashboardService, admin controllers and views; Playwright harness, E2E-06…08; report sections 3.1, 3.2, "
     "3.4.4–3.6, the consolidated Final report and the Final demo video"),
]

AI_ROWS = [
    ["Claude Code (Anthropic), 29 Nov 2026", "Implementation of the Part 2 design",
     "Generate the services, controllers, views and EF Core model from our class diagrams, CRC cards, BR1–BR18 and assumptions A-01…A-08",
     "Kept the structure of the design; fixed what our tests found: unpaid PayPal orders on the kitchen board, an EF query of the menu, "
     "the refused-voucher message shown only in English (browser check M-02)",
     "{UNIT} unit tests, {E2E} Playwright tests and 4 browser checks; each increment applied to main only after a local test run"],
    ["ChatGPT ImageGen (OpenAI), 29 Nov 2026", "Illustrations of the landing and sign-in pages",
     "Redraw the phone, tourists and skyline pictures in the style and sharpness of the hero; draw a 16:10 Saigon postcard for phones "
     "(river, Bitexco tower, phở, bánh mì, delivery rider)",
     "Resized and compressed to WebP, CSS adjusted. The other landing pictures come from the team's SaigonBite landing kit; its "
     "prompts are kept in asset-prompts.md, the tool that drew them is not recorded",
     "524H0055 checked both sign-in pages and the landing page on 22 screen sizes in Vietnamese and English (pull request #4)"],
    ["Claude Code (Anthropic), 29 Nov 2026", "Test cases",
     "Turn the Team Workbook test cases T-01…T-60 and S-01…S-15 into xUnit tests; write the Playwright suite",
     "Kept the workbook IDs; added tests for UC2, accounts and the Change Request, each with its own ID",
     "Boundary values checked by hand against BR1–BR14; worked examples recalculated (205,000 and 269,000)"],
    ["Claude Code (Anthropic), 29 Nov 2026", "Report, diagrams, slides and demo video",
     "Draft section texts, RTM rows and diagrams of the system as built; read the ER diagram from the database; propose a Change Request "
     "scenario from the example in the specification (ZaloPay); script the captioned screen recording of the demo",
     "Used as drafts; decisions and wording checked by both members; the video shows the real app, not mock-ups",
     "Checked against the rubric, the Part 3 instructions and the code; verdicts generated from the test result files"],
]

RUN_DATE = "7 December 2026"

CR_TEXT = ("Add one new payment method for Local Customers – the ZaloPay e-wallet – next to MoMo, VNPay and COD, without changing how "
           "the existing methods work. The team set this Change Request in Week 5 from the example the specification gives "
           "(\"a new payment method\") and treated it as a request from the client.")

QA_TEXT = [
    ("Scope and levels. ",
     "Three levels of tests check the two main use cases: unit tests of the business layer (xUnit; services that use the database run "
     "on SQLite in memory), end-to-end tests through a real browser (Playwright, Tier 4) and four browser checks of the supporting "
     "admin screens. Cases come from the post-conditions of the use case specifications in Part 2 and from the Test Cases sheet of "
     "the Team Workbook, whose IDs T-01 to T-60 are kept unchanged."),
    ("IDs. ",
     "T- and S- are the workbook IDs. Every other unit test carries its ID in the test name: PR (pricing), SM (state machine), PS "
     "(payment strategies), OS (order service) and R1 (report R1) for UC1; H (hubs) for UC2; AC (accounts) for supporting use case E; "
     "CR for the Change Request. The four VNPay Sandbox tests were written without an ID and are traced as VP-01 to VP-04 by their "
     "method names. E2E- are the Playwright tests and M- the browser checks."),
    ("Environment. ",
     "Windows 11, .NET SDK 8.0.421, SQL Server 2022 on localhost, Microsoft Edge headless for Playwright 1.49, on the code of tag "
     "v1.1.0 (commit 9f8696e). The end-to-end run starts the application clock at 15:00 Vietnam time, so the worked examples do not "
     "depend on the hour of the run, and switches the grading page on for E2E-09…11."),
    ("Results. ",
     "{nu} unit tests, {ne} end-to-end tests and 4 browser checks were run on {d}; all passed. A failing case would show Fail and no "
     "actual result in the table below."),
]

EPBVA_TEXT = [
    ("How the cases were chosen. ",
     "For every numeric threshold in BR1–BR12 and BR14 the input is split into equivalence partitions (the valid range and the "
     "invalid ranges on each side) and tested on the boundary and one step either side of it. The step is the smallest unit the rule "
     "can see: 1 ₫ for item subtotals, 0.01 km for distance, 1 minute for time, one percentage point for hub load, one portion or "
     "one line, and 1,000 ₫ for rounded totals (BR14). Rules with a fixed set of values (customer type, voucher state, item "
     "availability) get one case per partition."),
    ("Count. ",
     "T-01 to T-51 are 51 boundary-value cases. With T-52, T-54, T-55 (3), T-59 (2), T-60, PR-01 to PR-05, AC-01 (6), AC-02 (6), "
     "AC-03 (2), AC-06, AC-07, H-01 (5) and H-05 (2) the suite runs 87 EP/BVA cases, well above the 20 required."),
]

STATE_TEXT = ("S-01 to S-15 are the State Tests sheet of the Team Workbook. Each case builds an order in the from-state, asks "
              "OrderStateMachine for the move as the given actor and expects a BusinessRuleException; it then checks that the status "
              "and the history did not change. T-57 and T-58 test two guards, and E2E-05 tries a move from a stale browser page, which "
              "the server rejects.")

EVIDENCE_TEXT = ("The figures below come from one run of dotnet test on the final code ({n} tests, {p} passed). The full lists are in "
                 "unit.trx and unit.html, kept with the release; the TRX file is also the source of every pass / fail in this report.")

TEST_CLASSES = {
    "PricingServiceTests": ("524H0055", "BR1–BR12 pricing: T-01…T-55, PR-01…PR-07"),
    "OrderStateMachineTests": ("524H0055", "BR15 transitions: SM-01…SM-07, S-01…S-15, T-57, T-58"),
    "PaymentStrategyTests": ("524H0055", "BR13, BR14 and PayPal: PS-01…PS-06, T-49…T-51, T-59, T-60"),
    "VnPaySandboxTests": ("524H0055", "VNPay Sandbox signature, IPN and refund: VP-01, VP-02"),
    "OrderServiceTests": ("524H0055", "UC1 CRUD on the database: OS-01…OS-07, T-52, T-53, T-56, T-59; R1-01; VNPay IPN and cancel: VP-03, VP-04"),
    "ChangeRequestTests": ("524H0055", "Change Request: CR-01…CR-04"),
    "HubTests": ("524H0169", "UC2 CRUD and hub load: H-01…H-09"),
    "AccountTests": ("524H0169", "BR18 and A-03: AC-01…AC-07"),
}

E2E_TEXT = [
    ("Harness. ",
     "tests/SaigonBite.E2E uses Playwright for .NET with Microsoft Edge in headless mode. tests/run-e2e.ps1 creates a separate "
     "database, builds and starts the app on port 5090 with the clock at 15:00 and 14 days of seeded history, runs the tests and "
     "stops the app. Each test signs in through the real login page, records a trace and keeps screenshots. Assertions read the price "
     "lines by their data-testid, so a test checks the same numbers the customer sees."),
    ("Continuous integration. ",
     "The GitHub Actions workflow .github/workflows/part3.yml (added by 524H0055) builds the solution with warnings treated as "
     "errors, runs the unit tests and then the Playwright suite against SQL Server LocalDB on every push to main, and keeps the TRX "
     "files, the HTML log and the traces as an artifact. The run of the release commit 9f8696e passed 160 unit and 11 end-to-end tests."),
    ("Result. ",
     "{p} of {n} end-to-end tests passed. The run keeps e2e.trx, e2e.html, the application log and one trace per browser session "
     "(open with npx playwright show-trace)."),
]

RTM_TEXT = ("The matrix is the final state of the table started in Part 1. A verdict is computed from the tests in the Test IDs "
            "column: Pass when every listed test passed in the runs of " + RUN_DATE + ".")

PAYPAL_NOTE = ("FR36: the live gateway is VNPay Sandbox. On the first hosted copy (Somee, 29 November 2026) 524H0055 paid order "
               "SB-26-01194 (205,000 ₫) on the VNPay test page; the signed IPN marked it Paid with VNPay transaction 15752947 "
               "(section 3.4.5). The Azure copy used for grading runs the labelled VNPay simulation, because the merchant settings "
               "were not moved to the new address. A refund through the VNPay refund API was not confirmed by the gateway; it is "
               "covered by VP-02 and VP-04, and the simulated refund by E2E-10. The PayPal client and strategy were tested with the "
               "buyer approval simulated, since no PayPal sandbox keys could be issued (section 3.2).")

RUN_TEXT = ("clone the repository at tag v1.1.0 and run `dotnet run --project src/SaigonBite.Web` with SQL Server on localhost. The "
            "database is created and filled on the first start. Demo accounts and the database setup are in readme.txt.")

DEMO_TEXT = ("At the live demo on 30 November 2026 (release v1.0.0) 524H0055 ran UC1: a Local Customer places the specification example (205,000 ₫, COD), edits it while Placed and "
             "cancels another order; a Foreign Tourist pays 269,000 ₫ through PayPal (simulated approval); on the hosted app an order "
             "is paid through the VNPay Sandbox test page; the kitchen and the shipper finish the COD order; "
             "R1 is opened. 524H0169 ran UC2: creates a hub, lowers a capacity and watches the load band change, tries to deactivate "
             "the busy Hub D1 (refused, A-07) and deactivates an idle hub; the dashboard and R2 are opened. The Playwright suite closed "
             "the demo. The video and the grading page follow the same order of steps.")

CONTRIB_TEXT = ("We, the members of Team G7, agree on the ownership below. Each member is responsible for the work listed for them "
                "and can explain it. The UC1 increments were prepared as patches by 524H0169 and tested and applied to main by "
                "524H0055, who owns UC1 (report section 3.1, Roles in Git). The Playwright harness, the Part 3 report and the slides "
                "are shared and were reviewed by both members.")

HOSTING_TEXT = ("Azure App Service (Linux) with an Azure SQL Database, set up by 524H0055 for release v1.1.0. The connection string "
                "and the seed passwords are App Service settings, not files in Git; the first start applies the migration and seeds the "
                "demo data. /demo opens each role without a password while Grading:PublicRoles is on. The Part 3 copy on Somee Free "
                "(IIS, SQL Server 2022 Express) ran release v1.0.0 with the VNPay Sandbox keys. A student subscription or a free host "
                "can expire, so the video and the tagged repository are the permanent evidence.")
