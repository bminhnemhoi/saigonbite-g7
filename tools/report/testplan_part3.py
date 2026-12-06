"""Test plan of the Part 3 report (section 3.4.1).

Each row: (Test ID, description, input data, expected result, actual result, FR / BR).
T-01 to T-60 are the Test Cases sheet of the Team Workbook. The other IDs are written in the test names
(PR-, SM-, PS-, OS- for UC1; H-, AC- for UC2 and accounts; CR- for the Change Request; E2E- for Playwright).
Pass / fail is not typed here: build_part3.py reads it from the TRX files of the test run.
"""

OK = "Accepted"


def rej(rule):
    return f"Rejected with {rule} message"


UNIT_UC1 = [
    # ---- BR1 ----
    ("T-01", "Minimum subtotal, just below", "S = 49,999; other conditions valid", "Order rejected (BR1)", rej("BR1"), "FR9 / BR1"),
    ("T-02", "Minimum subtotal, on the boundary", "S = 50,000", "Passes the BR1 check", OK, "FR9 / BR1"),
    ("T-03", "Minimum subtotal, just above", "S = 50,001", "Passes the BR1 check", OK, "FR9 / BR1"),
    # ---- BR2 ----
    ("T-04", "Coverage, just inside 8 km", "distance = 7.99 km", "Passes coverage", OK, "FR10 / BR2"),
    ("T-05", "Coverage, on the boundary", "distance = 8.00 km", "Passes coverage", OK, "FR10 / BR2"),
    ("T-06", "Coverage, just outside", "distance = 8.01 km", "Order rejected (BR2)", rej("BR2"), "FR10 / BR2"),
    # ---- BR3 ----
    ("T-07", "Delivery fee, end of the first band", "distance = 2.00 km; S < 300,000", "D = 15,000", "D = 15,000", "FR11 / BR3"),
    ("T-08", "Delivery fee, start of the second band", "distance = 2.01 km", "D = 20,000", "D = 20,000", "FR11 / BR3"),
    ("T-09", "Delivery fee, second band, whole km", "distance = 3.00 km", "D = 20,000", "D = 20,000", "FR11 / BR3"),
    ("T-10", "Delivery fee, extra started km", "distance = 3.01 km", "D = 25,000", "D = 25,000", "FR11 / BR3"),
    ("T-11", "Delivery fee, end of the second band", "distance = 5.00 km", "D = 30,000", "D = 30,000", "FR11 / BR3"),
    ("T-12", "Delivery fee, start of the third band", "distance = 5.01 km", "D = 37,000", "D = 37,000", "FR11 / BR3"),
    ("T-13", "Delivery fee, maximum distance", "distance = 8.00 km", "D = 51,000", "D = 51,000", "FR11 / BR3"),
    # ---- BR4 ----
    ("T-14", "Rush hour, one minute before lunch", "placed 10:59 (UTC+7); D = 15,000", "R = 0", "R = 0", "FR12 / BR4"),
    ("T-15", "Rush hour, lunch starts", "placed 11:00", "R = 3,000", "R = 3,000", "FR12 / BR4"),
    ("T-16", "Rush hour, last lunch minute", "placed 12:59", "R = 3,000", "R = 3,000", "FR12 / BR4"),
    ("T-17", "Rush hour, lunch ends (end excluded)", "placed 13:00", "R = 0", "R = 0", "FR12 / BR4"),
    ("T-18", "Rush hour, one minute before dinner", "placed 17:29", "R = 0", "R = 0", "FR12 / BR4"),
    ("T-19", "Rush hour, dinner starts", "placed 17:30", "R = 3,000", "R = 3,000", "FR12 / BR4"),
    ("T-20", "Rush hour, last dinner minute", "placed 19:29", "R = 3,000", "R = 3,000", "FR12 / BR4"),
    ("T-21", "Rush hour, dinner ends (end excluded)", "placed 19:30", "R = 0", "R = 0", "FR12 / BR4"),
    # ---- BR6 ----
    ("T-22", "Free delivery, just below", "S = 299,999; rush hour; rain on", "D and R charged; R2 = 10,000", "D, R charged; R2 = 10,000", "FR14 / BR6"),
    ("T-23", "Free delivery, on the boundary", "S = 300,000; rush hour; rain on", "D = 0, R = 0, R2 = 10,000", "D = 0, R = 0, R2 = 10,000", "FR14 / BR6"),
    ("T-24", "Free delivery, just above", "S = 300,001; rush hour; rain on", "D = 0, R = 0, R2 = 10,000", "D = 0, R = 0, R2 = 10,000", "FR14 / BR6"),
    # ---- BR7 ----
    ("T-25", "Quiet Kitchen, just below 30 %", "hub load 29 %; S = 100,000", "Q = 10,000", "Q = 10,000", "FR15 / BR7"),
    ("T-26", "Quiet Kitchen, on the boundary", "hub load 30 %; S = 100,000", "Q = 0", "Q = 0", "FR15 / BR7"),
    ("T-27", "Quiet Kitchen, just above", "hub load 31 %; S = 100,000", "Q = 0", "Q = 0", "FR15 / BR7"),
    # ---- BR8 ----
    ("T-28", "Hub protection, below 90 %", "hub load 89 %", "Order accepted", OK, "FR7 / BR8"),
    ("T-29", "Hub protection, 89.5 % (not rounded up)", "hub load 89.5 %", "Order accepted", OK, "FR7 / BR8"),
    ("T-30", "Hub protection, on the boundary", "hub load 90 %", "Order refused, choose another hub", rej("BR8"), "FR7 / BR8"),
    ("T-31", "Hub protection, above", "hub load 91 %", "Order refused, choose another hub", rej("BR8"), "FR7 / BR8"),
    # ---- BR9 ----
    ("T-32", "Voucher minimum subtotal, just below", "S = 99,999; 10 % voucher, minimum 100,000, cap 30,000", "Voucher refused, order priced without it",
     "Voucher refused (BR9), V = 0", "FR16 / BR9"),
    ("T-33", "Voucher minimum subtotal, on the boundary", "S = 100,000; Q = 0", "V = 10,000", "V = 10,000", "FR16 / BR9"),
    ("T-34", "Voucher, no intermediate rounding", "S = 100,001; Q = 0", "V = 10,000.1", "V = 10,000.1", "FR16 / BR9"),
    ("T-35", "Voucher cap, just below", "S = 299,990; Q = 0", "V = 29,999", "V = 29,999", "FR16 / BR9"),
    ("T-36", "Voucher cap, on the boundary", "S = 300,000; Q = 0", "V = 30,000", "V = 30,000", "FR16 / BR9"),
    ("T-37", "Voucher cap, above", "S = 300,010; Q = 0", "V = 30,000 (capped)", "V = 30,000", "FR16 / BR9"),
    # ---- BR11 ----
    ("T-38", "Rounding, below the half", "raw total = 64,499", "Total = 64,000", "Total = 64,000", "FR17 / BR11"),
    ("T-39", "Rounding, exactly the half", "raw total = 64,500", "Total = 65,000", "Total = 65,000", "FR17 / BR11"),
    ("T-40", "Rounding, above the half", "raw total = 64,501", "Total = 65,000", "Total = 65,000", "FR17 / BR11"),
    # ---- BR12 ----
    ("T-41", "Quantity per line, below minimum", "one line, quantity 0", "Rejected (BR12)", rej("BR12"), "FR8 / BR12"),
    ("T-42", "Quantity per line, minimum", "quantity 1", "Accepted", OK, "FR8 / BR12"),
    ("T-43", "Quantity per line, maximum", "quantity 20", "Accepted", OK, "FR8 / BR12"),
    ("T-44", "Quantity per line, above maximum", "quantity 21", "Rejected (BR12)", rej("BR12"), "FR8 / BR12"),
    ("T-45", "Lines per order, empty cart", "0 lines", "Rejected (BR12)", rej("BR12"), "FR8 / BR12"),
    ("T-46", "Lines per order, minimum", "1 line", "Accepted", OK, "FR8 / BR12"),
    ("T-47", "Lines per order, maximum", "30 lines", "Accepted", OK, "FR8 / BR12"),
    ("T-48", "Lines per order, above maximum", "31 lines", "Rejected (BR12)", rej("BR12"), "FR8 / BR12"),
    # ---- BR14 ----
    ("T-49", "COD limit, below", "total 999,000; COD", "COD allowed", "COD strategy returned", "FR19 / BR14"),
    ("T-50", "COD limit, on the boundary", "total 1,000,000; COD", "COD allowed", "COD strategy returned", "FR19 / BR14"),
    ("T-51", "COD limit, above", "total 1,001,000; COD", "COD refused", rej("BR14"), "FR19 / BR14"),
    # ---- EP, integration and state ----
    ("T-52", "Heavy-rain surcharge and its snapshot", "rain off, then on; edit after the flag changes", "R2 = 0, then 10,000; an edit keeps the stored flag",
     "R2 = 0 / 10,000; edit used the snapshot", "FR13, FR21 / BR5, BR17"),
    ("T-53", "Specification example placed end to end", "Local; S = 200,000; load 20 %; 3.2 km; 15:00; no voucher, no rain",
     "Q 20,000, F 180,000, D 25,000, total 205,000; order, payment and history stored", "Total 205,000; 1 order, 1 payment, 1 history row",
     "FR15, FR17 / BR7, BR9–BR11"),
    ("T-54", "FIXED voucher larger than S − Q", "S = 100,000; Q = 10,000; FIXED 120,000", "V = 90,000, F = 0", "V = 90,000, F = 0", "FR16 / BR9"),
    ("T-55", "Invalid vouchers (EP)", "inactive voucher; expired voucher; a second voucher", "Each refused", "3 of 3 refused (BR9)", "FR16 / BR9"),
    ("T-56", "Customer opens another customer's order", "Customer A requests an order of Customer B", "Access denied, no data shown",
     "Rejected (FR35); 403 in the web app", "FR27, FR35"),
    ("T-57", "Unassigned shipper picks up a Ready order", "Ready → Out for Delivery by another shipper", "Rejected, order stays Ready",
     "Rejected (A-01); status Ready", "FR33, FR35 / BR15"),
    ("T-58", "COD delivered before cash is confirmed", "Out for Delivery → Delivered, cash not confirmed", "Rejected until cash confirmed",
     "Rejected (BR14); status unchanged", "FR19 / BR14"),
    ("T-59", "Local Customer pays with Apple Pay", "Local account; valid order; Apple Pay", "Rejected; only MoMo, VNPay, COD offered",
     rej("BR13") + "; no order stored", "FR18 / BR13"),
    ("T-60", "Foreign Tourist pays with MoMo", "Tourist account; valid order; MoMo", "Rejected; only Apple Pay, PayPal, COD offered",
     rej("BR13"), "FR18 / BR13"),
    # ---- extra pricing tests ----
    ("PR-01", "Quiet Kitchen with an unrounded load (A-06)", "load 29.6 %", "Q applied (29.6 % < 30 %)", "Q = 10 % of S", "FR15 / BR7"),
    ("PR-02", "Hub protection with an unrounded load (A-06)", "26 active of 29 = 89.66 %", "Order accepted", OK, "FR7 / BR8"),
    ("PR-03", "Voucher on its last valid day (A-05)", "today = end date", "Voucher applied", "V applied", "FR16 / BR9"),
    ("PR-04", "Item marked not available", "line with an unavailable item", "Rejected (BR12)", rej("BR12"), "FR8, FR29 / BR12"),
    ("PR-05", "Item of a brand the hub does not run", "line with a foreign brand", "Rejected (BR12)", rej("BR12"), "FR8 / BR12"),
    ("PR-06", "Tourist worked example (BR10 order)", "S 320,000; load 20 %; 2.4 km; 18:10; rain on; WELCOME10",
     "Q 32,000, V 28,800, D 0, R 0, R2 10,000, raw 269,200, total 269,000", "Total 269,000 (raw 269,200)", "FR13–FR17 / BR5–BR11"),
    ("PR-07", "Pricing speed (NFR1)", "1,000 quotes of 30 lines", "Each quote well under 1.5 s", "1,000 quotes in < 1.5 s", "NFR1"),
    # ---- state machine ----
    ("SM-01", "Allowed moves of Section C", "9 moves by the right actor (Placed → Confirmed … Out for Delivery → Failed)",
     "Each succeeds and adds one history row", "9 of 9 succeeded, 1 row each", "FR20 / BR15, NFR6"),
    ("SM-02", "COD delivered after cash confirmed", "Out for Delivery → Delivered, cash confirmed", "Delivered", "Delivered", "FR19, FR20 / BR14"),
    ("SM-03", "First history row", "new order", "History row (none → Placed)", "1 row, Placed", "NFR6"),
    ("SM-04", "Customer cancels another customer's order", "Placed → Cancelled by another customer", "Rejected", rej("FR35"), "FR35 / BR15"),
    ("SM-05", "Kitchen confirms an unpaid PayPal order", "Placed, PayPal approval pending → Confirmed", "Rejected until captured",
     "Rejected; status Placed", "FR36 / BR15"),
    ("SM-06", "Terminal states", "Delivered, Cancelled, Failed", "No next move", "No move allowed", "FR20 / BR15"),
    ("SM-07", "Transition table", "table in OrderStateMachine", "Exactly the 8 moves of Section C", "8 moves", "FR20 / BR15"),
    ("S-01…S-15", "Invalid order-state transitions (Table 3.6)", "15 forbidden moves", "Each rejected; order unchanged", "15 of 15 rejected",
     "FR20 / BR15, BR16"),
    # ---- payments ----
    ("PS-01", "Methods offered to a Local Customer", "customer type Local", "MoMo, VNPay, COD", "MoMo, VNPay, COD", "FR18 / BR13"),
    ("PS-02", "Methods offered to a Foreign Tourist", "customer type Tourist", "Apple Pay, PayPal, COD", "Apple Pay, PayPal, COD", "FR18 / BR13"),
    ("PS-03", "COD payment state", "COD order placed", "Payment Pending until cash confirmed", "Pending", "FR19 / BR14"),
    ("PS-04", "PayPal needs buyer approval", "PayPal order, no sandbox keys (simulated)", "ApprovalRequired with approval link",
     "ApprovalRequired + link", "FR36"),
    ("PS-05", "Refund of an online payment", "MoMo payment of 205,000 refunded", "Status Refunded, full amount", "Refunded, full amount", "FR23 / BR16"),
    ("PS-06", "Resolver open for extension", "resolver built from the registered strategies", "New strategy needs no resolver change",
     "Resolver lists every registered strategy", "NFR2"),
    # ---- order service (UC1 CRUD) ----
    ("OS-01", "Place at a full hub", "hub load 92 %", "Refused; nothing stored", "Rejected (BR8); 0 orders", "FR7 / BR8"),
    ("OS-02", "Payment fails during placement", "strategy returns Failed", "Rollback: no order, line, payment or history", "0 rows in all four tables",
     "NFR5"),
    ("OS-03", "Tourist PayPal order, approve and capture", "PayPal; approve; capture", "Payment Paid, capture ID stored", "Paid, capture ID stored", "FR36"),
    ("OS-04", "Edit pushes a COD order above 1,000,000 (A-08)", "Placed COD order edited to 20 × Phở bò (1,300,000)",
     "COD refused; saved after switching to MoMo", "BR14 refused; saved with MoMo, Paid", "FR21 / BR14"),
    ("OS-05", "Cancel an online-paid order", "Placed, MoMo paid; customer cancels", "Cancelled; full refund", "Cancelled; Refunded", "FR22, FR23 / BR16"),
    ("OS-06", "Cancel after cooking started", "Preparing; customer cancels", "Rejected", rej("BR16"), "FR22 / BR16"),
    ("OS-07", "Full COD delivery (supporting use case F)", "Placed → … → Delivered with cash confirmed", "Delivered, payment Paid, 6 history rows",
     "Delivered, Paid, 6 rows", "FR19, FR20, FR33 / BR14, BR15"),
    # ---- R1 revenue report (regression found in Part 3) ----
    ("R1-01", "R1 category totals add up to the revenue (one order spans three categories)",
     "COD order of Phở bò ×2, Gỏi cuốn ×1 or ×3, Poke ×3; R1 for that day and hub",
     "Category sum = KPI revenue = payment-method sum, in whole đồng",
     "419,000 = 117,140 + 31,538 + 270,322; 482,000 = 117,122 + 94,598 + 270,280", "FR25"),
    # ---- VNPay Sandbox gateway (Tier 4 a, added after the first release candidate) ----
    ("VP-01", "VNPay IPN with a changed amount", "signed IPN for order 12, 205,000 ₫; then the amount altered",
     "First notification read; the altered one rejected (signature)", "Read: order 12, 20,500,000 (minor units), paid; altered: rejected", "FR36 / BR13"),
    ("VP-02", "VNPay refund answer: finished or only accepted", "refund API returns status 00, then 05",
     "00 → Refunded; 05 → Refund pending; request signed and sent to sandbox.vnpayment.vn", "Refunded / RefundPending as expected", "FR23 / BR16"),
    ("VP-03", "Signed IPN settles a VNPay order once", "Local Customer pays with VNPay; IPN success or failure, sent twice",
     "Paid (or Failed) after the first IPN; the repeat changes nothing", "Settled once in both cases", "FR36"),
    ("VP-04", "Cancel a paid VNPay order when the refund API is unavailable", "Placed, VNPay paid; customer cancels; demo flag on / off",
     "Flag on: Cancelled, Refund pending; flag off: refused, order unchanged", "As expected in both cases", "FR22, FR23 / BR16"),
]

UNIT_UC2 = [
    ("H-01", "Load bands, compared unrounded (A-06)", "23/25, 26/29, 3/10, 8/27, 9/10", "Full, Normal, Normal, Quiet, Full", "5 of 5 bands as expected",
     "FR6 / BR7, BR8"),
    ("H-02", "What counts as load", "Hub TD (capacity 20): 4 Confirmed or Preparing, 1 Placed, 1 Delivered", "Load = 4 / 20 = 20 %",
     "4 active, load 20 %", "FR6 / BR8"),
    ("H-03", "Alternatives when a hub is full (A-04)", "Hub D1 at 92 %; customer address", "Active hubs below 90 % within 8 km, D1 excluded",
     "D1 excluded; list as expected", "FR7 / BR2, BR8"),
    ("H-04", "UC2 Create", "new hub, capacity 12, one brand, distances", "Hub active and offered to customers", "Hub active, offered with brands",
     "FR5"),
    ("H-05", "UC2 Create/Update with a bad capacity", "capacity 0; capacity −5", "Rejected (FR5)", "2 of 2 rejected (FR5)", "FR5"),
    ("H-06", "UC2 Create without a brand", "no brand selected", "Rejected (FR28)", rej("FR28"), "FR5, FR28"),
    ("H-07", "UC2 Update: lower capacity", "Hub TD with 4 active orders; capacity 20 → 4", "Load rises at once; hub Full, new orders refused",
     "Band Full; CanAccept = false", "FR5, FR6 / BR8"),
    ("H-08", "UC2 Delete with active orders (A-07)", "deactivate a hub with orders in progress", "Refused, hub stays active", "Rejected (A-07)", "FR24"),
    ("H-09", "UC2 Delete as soft-delete", "deactivate an idle hub", "IsActive = false; row kept for history", "Inactive; row kept", "FR24"),
    ("AC-01", "Vietnamese mobile number (BVA, EP)", "9, 10, 11 digits; prefix 02, 03, 09; a letter", "Only 10 digits with a valid prefix",
     "6 of 6 as expected", "FR3 / BR18"),
    ("AC-02", "Passport number (BVA)", "5, 6, 7, 9, 10 characters; a hyphen", "6–9 letters or digits only", "6 of 6 as expected", "FR4 / BR18"),
    ("AC-03", "Password length (BVA)", "7 and 8 characters", "8 accepted, 7 refused", "As expected", "FR2"),
    ("AC-04", "Unique identifier, hashed password", "tourist registered, then the same passport, then the same e-mail",
     "Both repeats refused; only a salted hash stored", "2 of 2 refused; PBKDF2 hash", "FR2, FR4 / NFR4"),
    ("AC-05", "Sign-in before verification (A-03)", "new account, then the right code", "Sign-in refused, then allowed", "As expected", "FR2, FR3"),
    ("AC-06", "Code expiry (A-03)", "code used after 5 min + 1 s", "Refused", "Refused", "FR3"),
    ("AC-07", "Wrong code attempts (A-03)", "5 wrong codes, then the right one", "Refused after the 5th", "Refused", "FR3"),
    # ---- change request ----
    ("CR-01", "ZaloPay offered to Local Customers", "customer type Local", "MoMo, VNPay, COD and ZaloPay", "4 methods incl. ZaloPay", "CR / BR13"),
    ("CR-02", "ZaloPay not offered to tourists", "customer type Tourist", "Apple Pay, PayPal, COD only", "As expected", "CR / BR13"),
    ("CR-03", "ZaloPay pays and refunds", "ZaloPay payment; refund", "Paid, then Refunded", "Paid; Refunded", "CR / BR16"),
    ("CR-04", "Existing strategies unchanged", "resolve the five old methods", "Same classes and groups as before", "5 of 5 unchanged", "CR / NFR2"),
]

E2E = [
    ("E2E-01", "Local customer orders the specification example, COD", "0912345678; Hub TD; 2 × Phở bò, gỏi cuốn, bánh mì; Landmark 81",
     "S 200,000, Q 20,000, D 25,000, total 205,000; Apple Pay, PayPal locked; status Placed", "Total 205,000; status Placed", "UC1 C; FR9–FR17 / BR13"),
    ("E2E-02", "Tourist pays with PayPal", "emma.wilson; rain on; WELCOME10; S 320,000", "V 28,800, D 0, R2 10,000, total 269,000; MoMo locked; capture ID",
     "Total 269,000; Paid with capture ID", "UC1 C; FR36 / BR5, BR6, BR9"),
    ("E2E-03", "Kitchen confirms, prepares, marks ready", "kitchen.td; order of E2E-01 type", "Order in the Ready column; customer sees it",
     "Ready; customer page updated", "UC1 R; FR20 / BR15"),
    ("E2E-04", "Admin assigns a shipper; COD delivered", "admin; shipper.an", "Deliver disabled until cash confirmed; Delivered and Paid",
     "Delivered; payment Paid", "F; FR19, FR33 / BR14, A-01"),
    ("E2E-05", "Stale cancel button after cooking started", "customer page open while the kitchen moves to Preparing", "Server rejects; status stays Preparing",
     "BR15 message; Preparing", "UC1 D; FR22 / BR15, BR16"),
    ("E2E-06", "R1 against the dashboard", "admin; R1 with its default dates, then the dashboard for the same dates", "Method rows add up; same revenue and orders as the dashboard", "Equal", "FR25, FR37"),
    ("E2E-07", "R2 against the dashboard", "admin; R2 with its default dates, then the dashboard for the same dates", "Same average preparation time; Hub GV listed; D1 at 92 %", "Equal; GV listed",
     "UC2 R; FR26, FR37 / A-07"),
    ("E2E-08", "UC2 CRUD in the browser", "admin; new hub T####", "Capacity 0 refused; create, edit, deactivate; D1 cannot be deactivated",
     "As expected", "UC2 CRUD; FR5, FR24 / A-07"),
    ("E2E-09", "One order through every role from the demo page", "/demo at 360 px; local customer, 2 × Phở bò tái + bánh mì, COD; "
     "then kitchen, assignment, shipper, customer; tourist order", "Same order code Delivered on the customer page; /admin refused "
     "without a role; a tourist cannot open the local customer's order (403)", "Delivered; 403 for the other customer",
     "UC1 C/R, F, UC2 R; FR20, FR27, FR35 / BR15"),
    ("E2E-10", "Simulated VNPay payment refunded on cancel", "/demo local customer; VNPay; cancel while Placed",
     "Payment Paid, then Refunded after the cancel", "Paid → Refunded", "UC1 D; FR22, FR23 / BR16"),
    ("E2E-11", "Role screens in Vietnamese and English", "/demo; checkout, kitchen, admin, shipper and tourist screens; keyboard choice of "
     "a payment method; admin orders at 360 px", "Controls reachable and labelled in both languages; no horizontal scroll",
     "As expected in VI and EN", "NFR3"),
]

MANUAL = [
    ("M-01", "Admin edits a menu item and marks one sold out", "admin; Bánh mì thịt nướng 35,000 → 38,000; Cơm tấm sườn not available",
     "Menu shows 38,000; Cơm tấm cannot be added", "38,000 shown; Cơm tấm shown as Hết món (Sold out), no Add button", "FR29 / BR12"),
    ("M-02", "Admin creates a voucher and deactivates WELCOME10", "admin: TEST20 (FIXED 20,000, min. 100,000), WELCOME10 deactivated; customer cart at Hub TD", "TEST20 applies; WELCOME10 refused with a reason",
     "WELCOME10 refused (Mã WELCOME10 đã ngừng áp dụng); TEST20 gives V = 20,000", "FR30 / BR9"),
    ("M-03", "Admin deactivates a customer", "admin deactivates customer 0901234561, who then signs in", "Customer cannot sign in; account kept in the list", "Sign-in refused with the FR31 message; row kept, shown Inactive", "FR31, FR24"),
    ("M-04", "Phone width and language switch", "tourist account; 7 customer pages at 390 px, switched to VI and to EN with the header switch", "No horizontal scroll; the page follows the switch", "14 page views, widest 390 px; each view in the chosen language (html lang vi / en)", "NFR3"),
]
