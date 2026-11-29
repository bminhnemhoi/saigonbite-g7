// Team G7 – SaigonBite – Presentation 3 (Final Product Demo, 10–15 minutes).
// Usage: SKILL_DIR=<pptx skill dir> node build_slides_p3.js <out.pptx> <facts.json>
// facts.json is written by tools/report/build_part3.py --facts, so the numbers on the slides match the report.
const fs = require("fs");
const path = require("path");
const pptxgen = require("pptxgenjs");
const { applyTheme } = require(process.env.SKILL_DIR + "/scripts/apply_theme.js");
const OUT = process.argv[2] || "deck.pptx";
const F = JSON.parse(fs.readFileSync(process.argv[3], "utf8"));
// the counts in the speaker notes come from facts.json, like the numbers on the slides
const FILL = { UNIT: F.unit_total, E2E: F.e2e_total, EPBVA: F.epbva, INVALID: F.invalid, RTM: F.rtm_total };
const NOTES = require("./notes_p3.js").map(t => t.replace(/\{(UNIT|E2E|EPBVA|INVALID|RTM)\}/g, (_, k) => String(FILL[k])));
const GITHUB = "https://github.com/bminhnemhoi/saigonbite-g7";
const R = (...p) => path.resolve(__dirname, "../..", ...p);
const BRAND = (f) => R("design/brand", f), P3 = (f) => R("design/part3", f), SHOT = (f) => R("design/part3/screens", f);
const UML = (f) => R("design/uml/out", f), IMG = (f) => R("design/ui/assets/img", f);
const host = F.deploy.replace(/^https?:\/\//, "").replace(/\/$/, "");

const THEME = {
  name: "SaigonBite G7", headFontFace: "Segoe UI", bodyFontFace: "Segoe UI",
  colors: { dk1: "1F2933", lt1: "FFFFFF", dk2: "12263A", lt2: "F1F4F7", accent1: "E4572E", accent2: "1E8A5F", accent3: "E9A23B",
            accent4: "C0392B", accent5: "5B6B7A", accent6: "2E7DAF", hlink: "2E7DAF", folHlink: "5B6B7A" },
};

function dims(file) {
  const b = fs.readFileSync(file);
  if (b[0] === 0x89) return { w: b.readUInt32BE(16), h: b.readUInt32BE(20) };
  let i = 2;
  while (i < b.length) {
    const marker = b[i + 1], len = b.readUInt16BE(i + 2);
    if (marker >= 0xc0 && marker <= 0xc3) return { h: b.readUInt16BE(i + 5), w: b.readUInt16BE(i + 7) };
    i += 2 + len;
  }
  throw new Error("size? " + file);
}

const pres = new pptxgen();
pres.layout = "LAYOUT_WIDE";
pres.theme = { headFontFace: THEME.headFontFace, bodyFontFace: THEME.bodyFontFace };
pres.author = "Team G7 (524H0055, 524H0169)";
pres.title = "SaigonBite – Final Product Demo (Part 3)";
const C = pres.SchemeColor;
const LINE = "D9E0E6";

pres.defineSlideMaster({ title: "SB_DARK", background: { color: C.text2 }, objects: [] });
pres.defineSlideMaster({
  title: "SB_CONTENT", background: { color: C.background1 },
  margin: [0.4, 0.5, 0.45, 0.5],
  objects: [
    { rect: { x: 0, y: 7.12, w: 13.333, h: 0.38, fill: { color: C.background2 } } },
    { image: { x: 0.5, y: 7.17, w: 0.27, h: 0.27, path: BRAND("mark-512.png") } },
    { text: { text: "SaigonBite · Team G7 · Part 3 Final Product Demo", options: { x: 0.85, y: 7.15, w: 7, h: 0.3, fontSize: 10, color: C.accent5, isTextBox: true } } },
    { image: { x: 0.45, y: 0.24, w: 1.12, h: 0.62, path: BRAND("tdtu-logo.png") } },
    { placeholder: { options: { name: "kicker", type: "body", x: 1.78, y: 0.28, w: 8.9, h: 0.32, fontSize: 11.5, bold: true, color: C.accent1, charSpacing: 1.5 }, text: "" } },
    { placeholder: { options: { name: "title", type: "title", x: 1.78, y: 0.56, w: 8.95, h: 0.72, fontSize: 26, bold: true, color: C.text2, align: "left", valign: "top" }, text: "" } },
  ],
  slideNumber: { x: 12.4, y: 7.15, w: 0.5, h: 0.3, fontSize: 10, color: C.accent5, align: "right" },
});

let n = 0;
function content(sect, kicker, title, who) {
  const s = pres.addSlide({ masterName: "SB_CONTENT", sectionTitle: sect });
  s.addText(kicker, { placeholder: "kicker" });
  s.addText(title, { placeholder: "title" });
  if (who) {
    s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 10.85, y: 0.36, w: 2.0, h: 0.42, rectRadius: 0.21, fill: { color: C.background2 }, line: { color: C.background2 }, objectName: "presenter chip" });
    s.addText([{ text: "Presenter  ", options: { color: C.accent5, fontSize: 10 } }, { text: who, options: { bold: true, color: C.text2, fontSize: 12 } }],
      { x: 10.85, y: 0.36, w: 2.0, h: 0.42, align: "center", valign: "middle", margin: 0, isTextBox: true });
  }
  s.addNotes(NOTES[n++]);
  return s;
}
function pic(s, file, x, y, maxW, maxH, opts = {}) {
  const d = dims(file); const r = d.w / d.h;
  let w = maxW, h = w / r;
  if (h > maxH) { h = maxH; w = h * r; }
  const ox = opts.align === "left" ? 0 : (maxW - w) / 2;
  s.addImage({ path: file, x: x + ox, y, w, h, altText: opts.alt || path.basename(file), objectName: opts.name || path.basename(file) });
  if (opts.frame) s.addShape(pres.shapes.RECTANGLE, { x: x + ox, y, w, h, fill: { type: "none" }, line: { color: "C8D1DA", width: 1 } });
  return { x: x + ox, y, w, h };
}
// a screenshot cropped to its top part (keeps the width, cuts long pages)
function shot(s, file, x, y, w, h, alt) {
  const d = dims(file);
  const fullH = w * d.h / d.w, visH = Math.min(fullH, h);
  s.addImage({ path: file, x, y, w, h: fullH, sizing: { type: "crop", x: 0, y: 0, w, h: visH }, altText: alt || path.basename(file) });
  s.addShape(pres.shapes.RECTANGLE, { x, y, w, h: visH, fill: { type: "none" }, line: { color: "C8D1DA", width: 1 } });
}
function card(s, x, y, w, h, head, body, opts = {}) {
  s.addShape(pres.shapes.RECTANGLE, { x, y, w, h, fill: { color: opts.fill || C.background1 }, line: { color: LINE, width: 1 } });
  s.addText(head, { x: x + 0.18, y: y + 0.1, w: w - 0.3, h: 0.34, fontSize: opts.hs || 14, bold: true, color: C.text2, valign: "top", margin: 0, isTextBox: true });
  s.addText(body, { x: x + 0.18, y: y + 0.46, w: w - 0.3, h: h - 0.52, fontSize: opts.bs || 12, color: C.text1, valign: "top", margin: 0, paraSpaceAfter: 3, isTextBox: true });
}
function stat(s, x, y, w, big, label) {
  s.addShape(pres.shapes.RECTANGLE, { x, y, w, h: 1.22, fill: { color: C.background2 }, line: { color: C.background2 } });
  s.addText(big, { x: x + 0.18, y: y + 0.1, w: w - 0.3, h: 0.62, fontSize: 30, bold: true, color: C.text2, margin: 0, valign: "middle", isTextBox: true });
  s.addText(label, { x: x + 0.18, y: y + 0.74, w: w - 0.3, h: 0.4, fontSize: 11.5, color: C.accent5, margin: 0, valign: "top", isTextBox: true });
}
function chip(s, x, y, w, text, fill, color) {
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y, w, h: 0.38, rectRadius: 0.19, fill: { color: fill }, line: { color: fill } });
  s.addText(text, { x, y, w, h: 0.38, fontSize: 11.5, bold: true, color, align: "center", valign: "middle", margin: 0, isTextBox: true });
}
const TH = (t) => ({ text: t, options: { bold: true, color: "FFFFFF", fill: { color: "12263A" }, fontSize: 11 } });
function table(s, rows, x, y, w, colW, fs = 11) {
  s.addTable(rows.map((r, i) => i === 0 ? r.map(TH) : r.map((c) => (typeof c === "string" ? { text: c } : c))),
    { x, y, w, colW, fontSize: fs, color: "1F2933", border: { type: "solid", pt: 0.75, color: LINE }, valign: "middle", margin: [3, 6, 3, 6], autoPage: false });
}

// ---------------------------------------------------------------- 1 title
pres.addSection({ title: "Opening" });
{
  const s = pres.addSlide({ masterName: "SB_DARK", sectionTitle: "Opening" });
  s.addImage({ path: IMG("ctx-night-skyline-river.jpg"), x: 0, y: 0, w: 13.333, h: 7.5, sizing: { type: "cover", w: 13.333, h: 7.5 }, altText: "Ho Chi Minh City skyline at night over the Saigon River" });
  s.addShape(pres.shapes.RECTANGLE, { x: 0, y: 0, w: 13.333, h: 7.5, fill: { color: C.text2, transparency: 22 }, line: { color: C.text2, transparency: 100 } });
  s.addShape(pres.shapes.RECTANGLE, { x: 0, y: 0, w: 7.6, h: 7.5, fill: { color: C.text2, transparency: 8 }, line: { color: C.text2, transparency: 100 } });
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 0.62, y: 0.45, w: 1.5, h: 0.9, rectRadius: 0.08, fill: { color: "FFFFFF" }, line: { color: "FFFFFF" } });
  s.addImage({ path: BRAND("tdtu-logo.png"), x: 0.72, y: 0.52, w: 1.3, h: 0.72, altText: "Ton Duc Thang University logo" });
  s.addImage({ path: BRAND("logo-horizontal-white.png"), x: 2.35, y: 0.42, w: 3.3, h: 0.96, altText: "SaigonBite logo" });
  s.addText("SOFTWARE ENGINEERING · SEM01_2627 · PART 3", { x: 0.7, y: 1.55, w: 7, h: 0.35, fontSize: 12, bold: true, color: C.accent1, charSpacing: 1.5, isTextBox: true });
  s.addText("Final Product Demo", { x: 0.7, y: 1.95, w: 7, h: 1.0, fontSize: 48, bold: true, color: C.background1, isTextBox: true });
  s.addText("SaigonBite, built and tested at Tier 4", { x: 0.7, y: 2.95, w: 6.6, h: 0.6, fontSize: 21, color: "D5DEE7", isTextBox: true });
  chip(s, 0.7, 3.75, 3.2, "Live: " + host, C.accent1, C.background1);
  chip(s, 4.0, 3.75, 3.1, "GitHub tag v1.0.0", "24384C", "D5DEE7");
  const ppl = [["Lê Xuân Khánh", "524H0055", "UC1 Place and Manage Orders · R1 · Tier 4 (a) VNPay Sandbox"], ["Ngô Bình Minh", "524H0169", "UC2 Manage Hubs & Capacity · R2 · Tier 4 (b) dashboard"]];
  ppl.forEach((p, i) => {
    const y = 4.55 + i * 0.98;
    s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 0.7, y, w: 6.4, h: 0.88, rectRadius: 0.1, fill: { color: "FFFFFF", transparency: 90 }, line: { color: "FFFFFF", transparency: 75 } });
    s.addText([{ text: p[0] + "  ", options: { bold: true, color: C.background1, fontSize: 17 } }, { text: p[1], options: { color: "B8C6D3", fontSize: 13 } }],
      { x: 0.95, y: y + 0.08, w: 6, h: 0.4, margin: 0, isTextBox: true });
    s.addText(p[2], { x: 0.95, y: y + 0.46, w: 6, h: 0.32, fontSize: 13, color: "F5B9A5", margin: 0, isTextBox: true });
  });
  s.addText("Tier 4 (c) Playwright end-to-end tests: both members  ·  Instructor: Phạm Thái Kỳ Trung", { x: 0.7, y: 6.6, w: 6.6, h: 0.45, fontSize: 12, color: "B8C6D3", isTextBox: true });
  s.addNotes(NOTES[n++]);
}

// ---------------------------------------------------------------- 2 overview
pres.addSection({ title: "Overview" });
{
  const s = content("Overview", "3.1 IMPLEMENTATION OVERVIEW", "Three layers, rules in one place, every result tested", "Minh");
  pic(s, P3("p3_components.png"), 0.45, 1.45, 7.4, 5.5, { frame: true });
  const st = [[`${F.unit_pass}/${F.unit_total}`, "unit tests passed (xUnit)"], [`${F.e2e_pass}/${F.e2e_total}`, "Playwright tests passed"],
              [`${F.epbva}`, "EP/BVA cases for BR1–BR14"], [`${F.invalid}`, "invalid transitions rejected"],
              [`${F.rtm_pass}/${F.rtm_total}`, "RTM rows with verdict Pass"], ["1 + 1", "Change Request: one class, one line"]];
  st.forEach((x, i) => stat(s, 8.15 + (i % 2) * 2.4, 1.5 + Math.floor(i / 2) * 1.38, 2.25, x[0], x[1]));
  s.addText("ASP.NET Core MVC · EF Core 8 Code First · SQL Server 2022 · Bootstrap 5 · xUnit · Playwright", { x: 8.15, y: 5.7, w: 4.7, h: 0.7, fontSize: 11.5, color: C.accent5, valign: "top", isTextBox: true });
}

// ---------------------------------------------------------------- 3 demo plan
{
  const s = content("Overview", "PRESENTATION 3 · RUNNING ORDER", "Each owner runs their own use case live", "Khánh");
  table(s, [
    ["Time", "Presenter", "What we show", "Accounts"],
    ["1:25", "Khánh", "UC1 Create, Read, Update, Delete – Local Customer, 205,000 ₫ with COD", "0912345678"],
    ["3:30", "Khánh", "Tier 4 (a) VNPay Sandbox on the hosted app; PayPal (simulated) for the Foreign Tourist, 269,000 ₫; kitchen and shipper finish an order", "hosted demo account · emma.wilson@example.com · kitchen.td · shipper.an"],
    ["4:50", "Khánh", "Order state machine: a forbidden move is rejected by the server", "–"],
    ["5:30", "Minh", "UC2 Create, Read, Update, Delete hubs; busy Hub D1 cannot be deactivated (A-07)", "admin@saigonbite.vn"],
    ["7:30", "Minh", "Tier 4 (b) dashboard: KPIs, live hub load, filters, heavy-rain switch", "admin"],
    ["8:20", "Khánh · Minh", "Reports live: R1 Revenue and R2 Hub Utilization", "admin"],
    ["9:20", "Khánh · Minh", "Change Request, tests and delivery", "–"],
  ], 0.5, 1.5, 12.35, [0.8, 1.45, 6.6, 3.5], 12.5);
  s.addText("Staff accounts end in @saigonbite.vn. The hosted sign-in page lists two public customer accounts; staff passwords of the hosted copy stay private.", { x: 0.5, y: 6.45, w: 12.3, h: 0.4, fontSize: 12, color: C.accent5, isTextBox: true });
}

// ---------------------------------------------------------------- 4 UC1 live
pres.addSection({ title: "UC1" });
{
  const s = content("UC1", "UC1 PLACE AND MANAGE ORDERS · OWNER 524H0055 · LIVE", "UC1: order, track, edit and cancel", "Khánh");
  shot(s, SHOT("p3-checkout-local.png"), 0.5, 1.45, 6.55, 5.5, "Local checkout with the BR10 price lines, total 205,000 VND");
  table(s, [
    ["", "Route → business method", "Tests"],
    ["Create", "POST /checkout/place → OrderService.PlaceAsync: price, BR8 again, pay, save in one transaction", "T-53, OS-01, OS-02, E2E-01"],
    ["Read", "GET /orders/{id} → GetAsync: own orders only (FR35), history and price snapshot", "T-56, E2E-03"],
    ["Update", "POST /orders/{id}/edit → EditAsync: only while Placed, re-priced from the snapshot (BR17)", "T-52, OS-04"],
    ["Delete", "POST /orders/{id}/cancel → CancelAsync: Placed or Confirmed (BR16), full refund (FR23)", "OS-05, OS-06, E2E-05"],
  ], 7.3, 1.5, 5.55, [0.85, 3.25, 1.45], 11);
  card(s, 7.3, 5.4, 5.55, 1.55, "Specification example, line by line", "S 200,000 − Q 20,000 (load 20 % < 30 %) + D 25,000 (3.2 km) = 205,000 ₫. Apple Pay and PayPal locked for a Local Customer (BR13).", { bs: 12 });
}

// ---------------------------------------------------------------- 5 Tier 4 (a) payment gateway
{
  const s = content("UC1", "TIER 4 (a) PAYMENT GATEWAY · FR36 · OWNER 524H0055", "VNPay Sandbox live on the host; PayPal kept", "Khánh");
  s.addText("VNPay Sandbox · Local Customer · on the hosted app", { x: 0.5, y: 1.42, w: 12.35, h: 0.35, fontSize: 13, bold: true, color: C.text2, margin: 0, isTextBox: true });
  const flow = [["SaigonBite", "builds the pay URL and signs it with HMAC-SHA512"], ["VNPay test page", "the customer pays with the sandbox test card"],
                ["Signed IPN", "VnPayController checks signature, amount and order"], ["Payment Paid", "only now can the kitchen confirm the order (SM-05)"]];
  flow.forEach((f, i) => {
    const x = 0.5 + i * 3.17;
    s.addShape(pres.shapes.RECTANGLE, { x, y: 1.85, w: 2.75, h: 1.1, fill: { color: C.background1 }, line: { color: LINE, width: 1 } });
    s.addText([{ text: f[0] + "\n", options: { bold: true, fontSize: 13, color: C.text2 } }, { text: f[1], options: { fontSize: 11, color: C.text1 } }],
      { x: x + 0.12, y: 1.92, w: 2.52, h: 0.98, valign: "top", margin: 0, isTextBox: true });
    if (i < flow.length - 1) s.addShape(pres.shapes.LINE, { x: x + 2.78, y: 2.4, w: 0.36, h: 0, line: { color: C.text2, width: 1.25, endArrowType: "triangle" } });
  });
  const shots = [["p3-checkout-tourist.png", "PayPal checkout of the Foreign Tourist: 269,000 ₫"], ["p3-paypal-done.png", "Back in SaigonBite: approval simulated, capture stored"]];
  shots.forEach((x, i) => {
    shot(s, SHOT(x[0]), 0.5 + i * 3.4, 3.35, 3.2, 2.0, x[1]);
    s.addText(x[1], { x: 0.5 + i * 3.4, y: 5.42, w: 3.2, h: 0.5, fontSize: 11, color: C.text1, valign: "top", margin: 0, isTextBox: true });
  });
  card(s, 7.3, 3.35, 5.55, 1.55, "Same Strategy, nothing else changed", "VnPayCheckoutStrategy calls VnPaySandbox when the host has keys and the simulation otherwise. Keys live only in the host settings. Tests VP-01…VP-04.", { bs: 12 });
  card(s, 7.3, 5.05, 5.55, 1.9, "PayPal kept, approval simulated", "We could not open a PayPal sandbox account: the SMS code never reached our phones. PayPalSandboxStrategy and IPayPalClient stay in the code; tests PS-04, OS-03, E2E-02.", { bs: 12 });
}

// ---------------------------------------------------------------- 6 state machine
{
  const s = content("UC1", "ORDER STATE MACHINE · BR15 · TEAM", "The server decides every status change", "Khánh");
  pic(s, UML("state_order.png"), 0.45, 1.45, 4.6, 5.5, { frame: true });
  shot(s, SHOT("E2E-05-rejected.png"), 5.35, 1.5, 4.3, 3.1, "E2E-05: a stale cancel is rejected by the server");
  s.addText("E2E-05: the customer's page is stale; the kitchen already started cooking. The server rejects the cancel and the status stays Preparing.", { x: 9.85, y: 1.5, w: 3.0, h: 3.0, fontSize: 12, color: C.text1, valign: "top", margin: 0, isTextBox: true });
  table(s, [
    ["Test", "Attempt", "Result"],
    ["S-01", "Delivered → Preparing (kitchen)", "Rejected: terminal state"],
    ["S-03", "Preparing → Cancelled (customer)", "Rejected: too late (BR16)"],
    ["S-11", "Placed → Confirmed (other hub's kitchen)", "Rejected: not the order's hub"],
    ["T-58", "Out for Delivery → Delivered, cash not confirmed", "Rejected until confirmed (BR14)"],
  ], 5.35, 4.8, 7.5, [0.75, 3.75, 3.0], 11);
}

// ---------------------------------------------------------------- 7 UC2 live
pres.addSection({ title: "UC2" });
{
  const s = content("UC2", "UC2 MANAGE HUBS & CAPACITY · OWNER 524H0169 · LIVE", "UC2: hubs and their capacity, full CRUD", "Minh");
  shot(s, SHOT("p3-hub-d1-blocked.png"), 0.5, 1.45, 7.0, 4.4, "Hub D1 cannot be deactivated while 24 orders are running");
  s.addText("Delete refused: Hub D1 still has active orders (A-07). Load 92 % = 23 ÷ 25, compared without rounding (A-06).", { x: 0.5, y: 5.95, w: 7.0, h: 0.8, fontSize: 12, color: C.text1, valign: "top", margin: 0, isTextBox: true });
  table(s, [
    ["", "Behaviour", "Tests"],
    ["Create", "Capacity a positive whole number (FR5); at least one active brand", "H-04, H-05, H-06"],
    ["Read", "Load = (Confirmed + Preparing) ÷ capacity; Quiet < 30 %, Full ≥ 90 %", "H-01, H-02, H-03"],
    ["Update", "New capacity used at once by BR7 and BR8", "H-07"],
    ["Delete", "Soft-delete; refused while orders run (A-07); kept in R2", "H-08, H-09"],
    ["Browser", "Create, edit, deactivate, busy hub refused", "E2E-08"],
  ], 7.75, 1.5, 5.1, [0.85, 3.05, 1.2], 11);
}

// ---------------------------------------------------------------- 8 dashboard
{
  const s = content("UC2", "TIER 4 (b) INTERACTIVE ADMIN DASHBOARD · FR37 · OWNER 524H0169", "Dashboard numbers match R1 and R2", "Minh");
  shot(s, SHOT("p3-dashboard.png"), 0.5, 1.45, 8.3, 5.5, "Admin dashboard");
  card(s, 9.05, 1.5, 3.8, 1.6, "What it shows", "KPIs, 14-day revenue, live hub load every 15 s, orders by state, payment mix, heavy-rain switch.", { bs: 12 });
  card(s, 9.05, 3.25, 3.8, 1.6, "Filters", "Date range and hub apply to every chart on the page.", { bs: 12 });
  card(s, 9.05, 5.0, 3.8, 1.9, "Checked against R1 and R2", "DashboardService calls the R1 and R2 services. E2E-06 and E2E-07 compare the numbers in the browser.", { bs: 12 });
}

// ---------------------------------------------------------------- 9 reports
pres.addSection({ title: "Reports" });
{
  const s = content("Reports", "REPORTS R1 AND R2 · LIVE", "Both reports, from the same order data", "Khánh · Minh");
  shot(s, SHOT("p3-r1.png"), 0.5, 1.45, 6.05, 4.5, "Report R1 Revenue");
  shot(s, SHOT("p3-r2.png"), 6.8, 1.45, 6.05, 4.5, "Report R2 Hub Utilization");
  card(s, 0.5, 5.6, 6.05, 1.35, "R1 Revenue · Khánh (FR25)", "By brand category and by payment method; Cancelled and Failed excluded; both tables add up to the same revenue; CSV export.", { bs: 11.5 });
  card(s, 6.8, 5.6, 6.05, 1.35, "R2 Hub Utilization · Minh (FR26)", "Orders handled, average preparation time (Confirmed → Ready), current load, Quiet Kitchen discounts; inactive Hub GV kept.", { bs: 11.5 });
}

// ---------------------------------------------------------------- 10 change request
pres.addSection({ title: "Change Request" });
{
  const s = content("Change Request", "3.3 CHANGE REQUEST · OWNER 524H0055", "A new payment method: one class, one line", "Khánh");
  pic(s, P3("p3_strategy.png"), 0.45, 1.45, 7.6, 5.5, { frame: true });
  s.addShape(pres.shapes.RECTANGLE, { x: 8.3, y: 1.5, w: 4.55, h: 2.45, fill: { color: "0F1E2D" }, line: { color: "0F1E2D" } });
  const code = ["// OrderingRegistration.cs", "AddScoped<IPaymentStrategy, MoMoStrategy>();", "AddScoped<IPaymentStrategy, VnPayStrategy>();", "AddScoped<IPaymentStrategy, CashOnDeliveryStrategy>();",
                "AddScoped<IPaymentStrategy, ApplePayStrategy>();", "AddScoped<IPaymentStrategy, PayPalSandboxStrategy>();", "AddScoped<IPaymentStrategy, ZaloPayStrategy>();  // CR"];
  s.addText(code.map((t, i) => ({ text: t, options: { breakLine: i < code.length - 1, color: i === 0 ? "7F93A8" : (i === 6 ? "F5B9A5" : "D5DEE7") } })),
    { x: 8.42, y: 1.6, w: 4.35, h: 2.25, fontFace: "Consolas", fontSize: 10, valign: "top", margin: 0, paraSpaceAfter: 3, isTextBox: true });
  card(s, 8.3, 4.1, 4.55, 1.45, `Commit ${F.cr_sha} · ${F.cr_files} files`, "Added ZaloPayStrategy and its 4 tests. Edited: enum value, DI line, label, checkout logo, CSS.", { bs: 11.5 });
  card(s, 8.3, 5.7, 4.55, 1.25, "Not edited", "MoMo, VNPay, COD, Apple Pay, PayPal and the resolver. CR-04 proves they still work.", { bs: 11.5 });
}

// ---------------------------------------------------------------- 11 QA
pres.addSection({ title: "QA" });
{
  const s = content("QA", "3.4 QA & TESTING · TIER 4 (c) PLAYWRIGHT", "Tests at three levels, results read from the test files", "Minh");
  table(s, [
    ["Level", "Tool", "Cases", "Result"],
    ["Unit: pricing, state machine, payments, UC1, UC2, accounts", "xUnit", String(F.unit_total), `${F.unit_pass} passed`],
    ["  of which EP/BVA (BR1–BR12, BR14, BR18)", "xUnit", String(F.epbva), "all passed"],
    ["  of which invalid order-state transitions", "xUnit", String(F.invalid), "all rejected"],
    ["End to end, real browser", "Playwright + Edge", String(F.e2e_total), `${F.e2e_pass} passed`],
    ["Browser checks of the admin screens", "Playwright script", String(F.manual_total), `${F.manual_pass} passed`],
    ["Every push to main", "GitHub Actions", "build + all tests", "green"],
  ], 0.5, 1.5, 7.3, [3.55, 1.45, 1.0, 1.3], 11);
  s.addText("BVA example – BR3 delivery fee", { x: 0.5, y: 4.95, w: 7.3, h: 0.35, fontSize: 13, bold: true, color: C.text2, margin: 0, isTextBox: true });
  table(s, [["km", "2.00", "2.01", "3.00", "3.01", "5.00", "5.01", "8.00"], ["D (₫)", "15,000", "20,000", "20,000", "25,000", "30,000", "37,000", "51,000"]],
    0.5, 5.35, 7.3, [0.9, 0.9, 0.9, 0.9, 0.9, 0.9, 0.9, 0.9], 11);
  s.addText("T-07 … T-13: the boundary and one step either side of each band.", { x: 0.5, y: 6.25, w: 7.3, h: 0.4, fontSize: 11.5, color: C.accent5, margin: 0, isTextBox: true });
  pic(s, R("docs/part3/evidence/evidence-unit-console.png"), 8.05, 1.5, 4.8, 5.45, { frame: true });
}

// ---------------------------------------------------------------- 12 delivery
pres.addSection({ title: "Delivery" });
{
  const s = content("Delivery", "VERSION CONTROL · DEPLOYMENT · REPORT", "What we hand in", "Minh");
  card(s, 0.5, 1.5, 6.05, 1.7, "Source code: GitHub tag v1.0.0", GITHUB.replace("https://", "") + "\nThe .zip of the tag is attached as a backup.", { bs: 12.5 });
  card(s, 6.8, 1.5, 6.05, 1.7, "Commits on main, counted by Git author", `Lê Xuân Khánh: ${F.commits_k} – VNPay Sandbox, R1 fix, UI pass, CI, deployment; applied the UC1 patches\nNgô Bình Minh: ${F.commits_m} – solution, UC2, catalogue, R2, dashboard, E2E harness; wrote the UC1 patches`, { bs: 12 });
  card(s, 0.5, 3.4, 6.05, 1.7, "Deployed app", host + " (Somee Free, ASP.NET Core 8, SQL Server 2022 Express).\nVideo demo in case the free host sleeps.", { bs: 12.5 });
  card(s, 6.8, 3.4, 6.05, 1.7, "TeamG7_Part3_Report.pdf", "Design vs Part 2 · Change Request note · test plan · EP/BVA · invalid transitions · evidence · RTM · deployment.", { bs: 12.5 });
  card(s, 0.5, 5.3, 12.35, 1.6, "Also in the submission", "readme.txt (repository, tag, deployed link, database setup, demo accounts) · signed Contribution Statement · these slides · Appendix.pdf (AI usage log).", { bs: 12.5 });
}

// ---------------------------------------------------------------- 13 close
pres.addSection({ title: "Close" });
{
  const s = pres.addSlide({ masterName: "SB_DARK", sectionTitle: "Close" });
  s.addImage({ path: IMG("ctx-night-ben-thanh.jpg"), x: 6.4, y: 0, w: 6.933, h: 7.5, sizing: { type: "cover", w: 6.933, h: 7.5 }, altText: "Ben Thanh Market lit up at night" });
  s.addShape(pres.shapes.RECTANGLE, { x: 6.4, y: 0, w: 6.933, h: 7.5, fill: { color: C.text2, transparency: 70 }, line: { color: C.text2, transparency: 100 } });
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 0.62, y: 0.42, w: 1.3, h: 0.78, rectRadius: 0.07, fill: { color: "FFFFFF" }, line: { color: "FFFFFF" } });
  s.addImage({ path: BRAND("tdtu-logo.png"), x: 0.71, y: 0.48, w: 1.12, h: 0.62, altText: "Ton Duc Thang University logo" });
  s.addImage({ path: BRAND("logo-horizontal-white.png"), x: 2.12, y: 0.41, w: 2.75, h: 0.8, altText: "SaigonBite logo" });
  s.addText("THANK YOU", { x: 0.7, y: 1.5, w: 5.5, h: 0.35, fontSize: 12, bold: true, color: C.accent1, charSpacing: 1.5, isTextBox: true });
  s.addText("Questions about UC1 or UC2", { x: 0.7, y: 1.85, w: 5.6, h: 1.1, fontSize: 32, bold: true, color: C.background1, isTextBox: true });
  const owners = [["UC1 · Lê Xuân Khánh", "pricing BR1–BR14, payments, VNPay Sandbox, R1, Change Request"], ["UC2 · Ngô Bình Minh", "hubs and capacity, load rules, dashboard, R2"]];
  owners.forEach((o, i) => {
    s.addText([{ text: o[0] + "\n", options: { bold: true, color: C.background1, fontSize: 16 } }, { text: o[1], options: { color: "C9D4DF", fontSize: 13 } }],
      { x: 0.7, y: 3.25 + i * 1.15, w: 5.5, h: 1.0, valign: "top", margin: 0, isTextBox: true });
  });
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 6.62, y: 6.12, w: 6.45, h: 0.95, rectRadius: 0.08, fill: { color: "FFFFFF" }, line: { color: "FFFFFF" }, objectName: "Links card" });
  s.addText([
    { text: "Live app", options: { bold: true, hyperlink: { url: F.deploy, tooltip: "Deployed SaigonBite" } } },
    { text: "    ·    ", options: { color: "8A97A5" } },
    { text: "GitHub repository", options: { bold: true, hyperlink: { url: GITHUB, tooltip: "Source code, tag v1.0.0" }, breakLine: true } },
    { text: host + "  ·  " + GITHUB.replace("https://", ""), options: { fontSize: 10, color: "5B6B7A" } },
  ], { x: 6.72, y: 6.17, w: 6.25, h: 0.85, fontSize: 14, align: "center", valign: "middle", margin: 0, isTextBox: true, objectName: "Project links" });
  s.addNotes(NOTES[n++]);
}

(async () => {
  if (n !== NOTES.length) throw new Error(`notes ${NOTES.length} but slides ${n}`);
  await pres.writeFile({ fileName: OUT });
  await applyTheme(OUT, THEME);
  const JSZip = require("jszip");
  const zip = await JSZip.loadAsync(fs.readFileSync(OUT), { createFolders: false });
  zip.forEach((p, f) => { if (f.dir) zip.remove(p); });   // folder entries break cloud co-editing
  fs.writeFileSync(OUT, await zip.generateAsync({ type: "nodebuffer", compression: "DEFLATE" }));
  console.log("wrote", OUT, "slides:", n);
})();
