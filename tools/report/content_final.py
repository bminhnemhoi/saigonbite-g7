"""Text of the consolidated Final report that is not part of Part 3 (cover, feedback, lessons, conclusions). Used by build_final.py."""

DATE = "7 December 2026"
DATE_SHORT = "07/12/2026"
VERSION = "v4.0 (Final)"
COVER_PART = "Final Report – Parts 1, 2 and 3: Requirements, Design, Implementation and Testing"

ABSTRACT = (
    "SaigonBite is a network of delivery-only kitchens in Ho Chi Minh City that serves Local Customers and Foreign Tourists on one "
    "platform, with prices that follow the load of each kitchen. This report brings together the three parts of Team G7's project. "
    "Part 1 turns the case study into 37 functional and 7 non-functional requirements, two owned use cases with full CRUD – UC1 Place "
    "and Manage Orders (Lê Xuân Khánh, 524H0055) and UC2 Manage Hubs & Capacity (Ngô Bình Minh, 524H0169) – and an ambiguity log. "
    "Part 2 designs them with use case specifications, sequence and state diagrams, CRC cards, a class diagram built around the "
    "Strategy pattern for payments, a three-layer MVC architecture and a Figma prototype. Part 3 delivers the system at Tier 4 "
    "(ASP.NET Core MVC, EF Core and SQL Server, Bootstrap) with a VNPay Sandbox payment, an interactive admin dashboard and Playwright "
    "tests: {UNIT} unit tests, {E2E} end-to-end tests and 4 browser checks pass on release v1.1.0, and every requirement in the "
    "traceability matrix has a passing test. The report closes with what each of us learnt and what we would do next.")

FEEDBACK_INTRO = ("The table lists the feedback the team received during the project and where this report applies it. Presentation "
                  "feedback was given orally; we wrote it down after each session. Internal reviews between the two members are listed "
                  "when they changed the submitted work.")

# (source, feedback received, what we changed and where, done)
FEEDBACK_ROWS = [
    ("Presentation 1",
     "The instructor approved the team's request to move from Tier 3 to Tier 4 (live sandbox payment, interactive admin dashboard, "
     "automated end-to-end tests).",
     "Cover and abstract set to Tier 4; 1.1 technology tier rewritten; FR36, FR37 (1.3) and NFR7 (1.4) added; Tier 4 parts designed in "
     "2.3.1, 2.4, 2.5, 2.6 and built in Part 3 (Table 3.4).", "Yes"),
    ("Presentation 1",
     "Assumptions A-01 (who assigns the shipper), A-02 (money after a Failed delivery) and A-06 (load rounding) were raised for "
     "confirmation.",
     "No change was asked for. The three assumptions were implemented as written and each has a test: A-01 by T-57 and E2E-04, A-02 "
     "by OS-05, A-06 by the unrounded load cases of BR7 and BR8 (3.4.2).", "Yes"),
    ("Presentation 2 and the Part 3 demo",
     "Draw the diagrams carefully and make the slides with care; no generic, AI-looking material.",
     "The Part 3 diagrams are drawn from the code and the live database, not by hand: components and Strategy from the classes, the ER "
     "diagram from SQL Server's own schema (Figures 3.1 and 3.3–3.5), the deployment as it runs (3.6). Every figure has a numbered caption that "
     "says what to read in it. Screens in the report and the video come from the running app. Appendix C repeats the main diagrams "
     "at full size. All AI help is declared in Appendix B.", "Yes"),
    ("Presentation 2 and the Part 3 demo",
     "The features and their presentation must match the chosen use cases and the chosen tier.",
     "3.1 now shows UC1 and UC2 operation by operation (Table 3.3) and step by step, with the alternate flows of Part 2; Table 3.4 "
     "names the code and the tests of each Tier 4 part; the RTM (3.5) links every requirement to its use case. Work that is not part of "
     "UC1, UC2 or Tier 4 is labelled as a supporting function.", "Yes"),
    ("Presentation 2 and the Part 3 demo",
     "The video must explain the use cases clearly and show the strongest features.",
     "The Final video (9 minutes, Vietnamese narration with subtitles and chapters) follows the use cases and names the owner of "
     "each scene: it opens with the Part 2 diagrams, then UC1 with a local and a tourist order, an edit re-priced from the snapshot, "
     "a cancel with refund, one order through kitchen, admin and shipper and a late cancel rejected by the state machine; UC2 with "
     "hub create and edit and the capacity bands; the dashboard and the rain flag; R1 and R2; then the VNPay Sandbox evidence, the "
     "Change Request and the test results (3.6).",
     "Yes"),
    ("Grading rehearsal after the live demo (team)",
     "Following one order through five roles needed five sign-ins in separate browser profiles.",
     "A grading page (/demo) now opens each role with one click and links each order to the next role (3.2, E2E-09). It is switched "
     "on only on the demo database.", "Yes"),
    ("Team review before the Final (524H0055 and 524H0169)",
     "Report texts still described release v1.0.0 and Somee; the VNPay evidence and the Azure copy had to be told apart; FR36 in Part 1 "
     "still named PayPal as the live gateway.",
     "Part 3 rewritten for release v1.1.0 and Azure, with the tests run again on that commit (3.4); 3.4.5 shows the VNPay Sandbox "
     "evidence from the first hosted copy and says what the Azure copy simulates; FR36 in 1.3 revised (see the note there).", "Yes"),
]

FR36_TEXT = ("The system shall take online payments through a live payment sandbox and verify the provider's signed result on the "
             "server before an order counts as paid. [Revised in the Final report: VNPay Sandbox for Local Customers is the live gateway "
             "(signed payment URL, signed IPN, refund request); the PayPal Orders v2 client for Foreign Tourists is kept with a labelled "
             "simulated approval because no PayPal sandbox keys could be issued – see 3.2.]")

# Lessons Learnt: (heading, [(lead, text), ...])
LESSONS = [
    ("Lessons Learnt: Lê Xuân Khánh (524H0055)", [
        ("What I owned. ",
         "UC1 Place and Manage Orders, the pricing and payment module, report R1, the Tier 4 payment gateway, the Change Request, CI and "
         "both deployments."),
        ("Requirements: a price is a record, not a calculation. ",
         "In Part 1 I treated the price as something the checkout computes. Writing UC1 showed that the same cart can cost a different "
         "amount a minute later, because hub load, rain and the time of day change. Storing the inputs and every price line on the order "
         "(BR17) settled the arguments we had about edits: an edited order is re-priced from what was true when it was placed, and the "
         "tests can repeat the worked examples exactly."),
        ("Design: the Strategy pattern paid for itself twice. ",
         "In Part 2 the payment interface looked like extra classes. The Change Request then cost one class and one line in the "
         "DI registration, and when no PayPal sandbox keys could be issued, VNPay replaced it as the live gateway the same way – the resolver and the "
         "other methods did not change. Choosing the variation point early is what made a late change cheap."),
        ("Implementation: the gateway decides, not the browser. ",
         "The page VNPay sends the customer back to only tells the browser what happened; it can be faked or never reached. "
         "So the order waits for VNPay's signed IPN, checks the amount and the reference, and settles only "
         "once. Because the IPN needs a public HTTPS address, I could only test it on the hosted copy, which taught me to deploy early. "
         "The refund request was sent but VNPay never confirmed it, so the app shows Refund pending instead of pretending it worked."),
        ("Testing: small numbers hide in rounding. ",
         "R1 showed category totals that differed from the grand total by one đồng (419,001 against 419,000). Rounding each category on "
         "its own was the cause; the fix shares out whole đồng by the largest remainders, and R1-01 keeps both cases as regression tests."),
        ("Process: show the system the way the grader will use it. ",
         "Following one order through five roles took five sign-ins in separate browser profiles. After the live demo I added the grading page and an end-to-end test for the whole "
         "handoff, moved the app to Azure and checked every screen in both languages at phone width. Next time I would plan the demo "
         "path in Week 5, not after it."),
    ]),
    ("Lessons Learnt: Ngô Bình Minh (524H0169)", [
        ("What I owned. ",
         "UC2 Manage Hubs & Capacity, accounts, menu, vouchers, report R2, the Tier 4 admin dashboard, the data model, the Playwright "
         "harness, and the assembly of the Part 2, Part 3 and Final reports."),
        ("Requirements: “90 %” needed a definition. ",
         "BR8 looked simple until I wrote the boundary tests: 26 active orders in a hub of 29 is 89.66 %, which shows as 90 % on screen. "
         "We wrote assumption A-06 – compare the unrounded value – and tested 89.5 %, 89.66 %, 90 % and 29.6 %. Writing the boundary test "
         "before the code is what showed the gap between the rule and the number on screen."),
        ("Design: never delete what history points to. ",
         "Deleting a hub would break the orders and R2 rows that refer to it. Deactivation keeps the row, hides the hub from customers and "
         "is refused while the hub still has active orders (A-07). The same rule then fitted menu items, vouchers and accounts, so FR24 "
         "became one pattern instead of four special cases."),
        ("Implementation: one source of numbers. ",
         "The dashboard and the two reports show the same figures, so I made DashboardService call the R1 and R2 services instead of "
         "writing its own queries. E2E-06 and E2E-07 compare the screens; if someone changes one report, the test fails rather than the "
         "instructor noticing two different revenue totals."),
        ("Testing: test behaviour, not wording. ",
         "A browser check failed after the interface was restyled because it looked for a badge text that had been removed, although the "
         "rule still worked. I rewrote it to check what the user can do – the sold-out item has no Add button. Tests tied to wording break "
         "for the wrong reasons."),
        ("Teamwork and Git. ",
         "Early on I prepared the UC1 increments as patches and Khánh applied them after running the tests, so Git shows me as author "
         "and him as committer (3.1). It was faster that week but made ownership harder to read later. I would now give each member their "
         "own branch from day one and review through pull requests, as we did for the R1 fix and the VNPay work."),
        ("Using AI tools. ",
         "AI assistance saved time on drafts and repetitive code, but every output still needed checking against BR1–BR18 and our own "
         "tests. The useful habit was to write the expected result first and let the test decide, and to declare each use in Appendix B."),
    ]),
]

CONCLUSIONS = [
    ("What was delivered. ",
     "Both owned use cases work with full CRUD on release v1.1.0: customers of both types order, edit and cancel within the rules, and "
     "the admin creates, edits and deactivates hubs while the load bands update. All pricing rules sit in one business-layer service "
     "and the order state machine rejects every forbidden move on the server. The Change Request was absorbed with one class and one "
     "registration line. The three Tier 4 parts – VNPay Sandbox payment, interactive dashboard and Playwright tests – are built and "
     "tested, and the GitHub Actions workflow runs the whole suite on every push."),
    ("Known limits. ",
     "The PayPal approval is simulated because no PayPal sandbox keys could be issued. The VNPay Sandbox payment was verified with a "
     "signed IPN on the first hosted copy, but a refund through the gateway was never confirmed, and the Azure copy used for grading "
     "runs the labelled VNPay simulation. Distances come from stored delivery areas, not a map service. NFR3 is checked on the main "
     "customer and staff screens in both languages, not on every admin screen at every width."),
    ("Recommendations. ",
     "(1) Register the VNPay merchant for the Azure address and confirm the refund flow end to end. (2) Replace stored distances with a "
     "map API and keep the stored values as a fallback. (3) Notify customers and kitchens of status changes in real time (SignalR) "
     "instead of refreshing pages. (4) Run a load test of the 90 % rule with several kitchens taking orders at the same time. (5) "
     "Extend the language and phone-width checks to all admin screens."),
]

CONTRIB_DATE = "Date: 07/12/2026"

# AI rows added for the Final (appended after the Part 1–3 rows). Khánh's rows come from his Final AI log (release v1.1.0).
AI_ROWS_FINAL = [
    ["Codex (OpenAI), 30 Nov – 5 Dec 2026", "Grading page, interface audit, Azure deployment and final files (524H0055)",
     "Add a grading entry with role switching; audit customer and staff screens; point guides and the release at Azure",
     "Kept the role switching, the screen fixes and the Azure guides; separated the signed Sandbox evidence from the Azure simulation",
     "Unit and Playwright runs on SQL Server (E2E-09…11), CI of commit 9f8696e, manual pass of the grading page"],
    ["Codex, OpenScreen and ElevenLabs, 5 Dec 2026", "Narrated 3-minute demo video (524H0055)",
     "Short walkthrough from the Part 2 design to the working product, both use cases and both reports, Vietnamese narration and "
     "readable captions",
     "Kept real interactions with the sample app; retimed the camera to the narration; the narration voice is synthetic",
     "Watched the export end to end, checked the QR code and the duration (03:00)"],
    ["Claude Code (Anthropic) and edge-tts (Microsoft), 7 Dec 2026", "Narrated 9-minute Final demo video (524H0169)",
     "Script the scenes from UC1, UC2, the reports and Tier 4; record them with Playwright on a fresh local database; Vietnamese "
     "narration, subtitles and chapter cards",
     "Kept real interactions with the app and the owner of each scene; the narration voice is synthetic (vi-VN-NamMinhNeural); "
     "every spoken number is the one on screen",
     "Frames checked every 20 s and at full size; audio and picture in sync; loudness -16 LUFS; no secrets on screen"],
    ["Claude Code (Anthropic), 7 Dec 2026", "Consolidated Final report (524H0169)",
     "Merge Parts 1–3 into the course template, update Part 3 for v1.1.0, draft the feedback log, conclusions and a first version of "
     "each member's lessons from our notes, commits and pull requests",
     "Lessons drafts checked against the commits, pull requests and test logs, then reviewed by their own author; Part 1 and 2 "
     "text kept as submitted except FR36 and the Tier 4 sentence of 1.1",
     "Tests run again on tag v1.1.0; every verdict read from the TRX files; PDF bookmarks and links checked"],
]

# 1.1, Technology tier: the Part 1 sentence named PayPal as the live gateway.
TIER_OLD = "(a) a live PayPal Developer sandbox integration (FR36)"
TIER_NEW = ("(a) a live payment sandbox integration (FR36; designed with PayPal, built with VNPay Sandbox because no PayPal "
            "sandbox keys could be issued – see the revised FR36 in 1.3 and section 3.2)")

# One list for the whole report: Parts 1–2 first, then the sources added in Part 3 and the Final.
REFERENCES = [
    "1. SE Final Project Specification: SaigonBite – Cloud-Kitchen Food Delivery Hub, v1.0. Introduction to Software Engineering, "
    "Sem01_2627 (business rules BR1–BR18, order lifecycle, deliverables and rubric).",
    "2. Case Study: SaigonBite – Cloud-Kitchen Food Delivery Hub. Introduction to Software Engineering, Sem01_2627.",
    "3. Student Survival Guide: SaigonBite Final Project, and the SE report and workbook templates. Introduction to Software "
    "Engineering, Sem01_2627.",
    "4. I. Sommerville, Software Engineering, 10th ed. Boston: Pearson, 2016.",
    "5. ISO/IEC/IEEE 29148:2018, Systems and software engineering – Life cycle processes – Requirements engineering.",
    "6. ISO/IEC 25010:2023, Systems and software engineering – Systems and software Quality Requirements and Evaluation (SQuaRE) – "
    "Product quality model.",
    "7. K. Schwaber and J. Sutherland, The Scrum Guide, November 2020.",
    "8. E. Gamma, R. Helm, R. Johnson and J. Vlissides, Design Patterns: Elements of Reusable Object-Oriented Software. "
    "Addison-Wesley, 1994 (Strategy pattern).",
    "9. G. J. Myers, C. Sandler and T. Badgett, The Art of Software Testing, 3rd ed. Wiley, 2011 (equivalence partitioning, "
    "boundary value analysis).",
    "10. Microsoft, ASP.NET Core MVC, ASP.NET Core Identity and Entity Framework Core documentation (table-per-type inheritance, "
    "owned entities, concurrency tokens), learn.microsoft.com, accessed November 2026.",
    "11. Microsoft, Azure App Service and Azure SQL Database documentation, learn.microsoft.com/azure, accessed December 2026.",
    "12. VNPAY, Sandbox API documentation – payment URL, return URL and IPN, query and refund, sandbox.vnpayment.vn/apis/docs, "
    "accessed November 2026.",
    "13. PayPal, REST APIs – Orders v2 and sandbox testing guide, developer.paypal.com, accessed November 2026.",
    "14. Microsoft, Playwright for .NET documentation, playwright.dev/dotnet, accessed November 2026.",
    "15. xUnit.net documentation, xunit.net, accessed November 2026.",
    "16. Photographs of dishes and Ho Chi Minh City used in the prototype and the app: Wikimedia Commons contributors, free licences "
    "(CC BY, CC BY-SA, public domain); full list in design/credits/IMAGE_CREDITS.md of the repository.",
]

APPENDIX_C_TEXT = ("Most diagrams already fill a landscape page in the body of the report. The four below were printed smaller there "
                   "and are repeated at full size. The vector (SVG) source of every diagram is in the repository under design/uml/out "
                   "and design/part3, so any of them can be zoomed without loss.")

# (figure, diagram, where in the body, source file)
APPENDIX_C_ROWS = [
    ("C.1", "Overall use case diagram", "Figure 2.1 (2.1)", "design/uml/out/usecase_overview.svg"),
    ("C.2", "Order lifecycle state diagram", "Figure 2.7 (2.3.3)", "design/uml/out/state_order.svg"),
    ("C.3", "Components as built", "Figure 3.1 (3.1)", "design/part3/p3_components.svg"),
    ("C.4", "Deployment as built", "Figure 3.11 (3.6)", "design/part3/p3_deployment.svg"),
    ("–", "Sequence diagrams of UC1, UC2 and the Tier 4 payment", "Figures 2.2–2.6", "design/uml/out/seq_*.svg"),
    ("–", "Class diagrams (users, orders, services, payment Strategy)", "Figures 2.8–2.11", "design/uml/out/class_*.svg"),
    ("–", "ER diagrams of Part 2 and as read from SQL Server", "Figures 2.12–2.13, 3.4–3.5", "design/uml/out/erd_*.svg, design/part3/p3_erd_*.svg"),
    ("–", "Payment Strategy as built", "Figure 3.3 (3.2)", "design/part3/p3_strategy.svg"),
]

VNPAY_CAPTION = ("VNPay Sandbox evidence from the first hosted copy (Somee, 29 November 2026, Vietnamese interface). Left: order "
                 "SB-26-01194, 205,000 ₫, paid on the VNPay test page; the signed IPN set the payment to Paid and stored VNPay "
                 "transaction 15752947. Right: the same order after the customer cancelled it while Placed; the payment shows Refund "
                 "pending because the gateway did not confirm the refund.")

DEMO_CAPTION = ("The grading page /demo on the Azure copy (release v1.1.0). Each button signs the visitor in as a seeded demo account; "
                "the order pages then link to the next role. E2E-09 follows one order through this page.")
