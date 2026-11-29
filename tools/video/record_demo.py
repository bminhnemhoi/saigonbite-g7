"""Record the Part 3 demo video: every flow of UC1, UC2, Tier 4 and both reports, with captions.

  python record_demo.py <base_url> <out_dir> <facts.json>

Run it against a fresh demo database with the clock at 15:00 (tools: tests/run-e2e.ps1 shows how), so the worked
examples are 205,000 and 269,000. Each actor gets its own browser context; Playwright records one video per context.
A caption bar and a cursor are drawn by a small script injected into every page. ffmpeg then adds title cards and
joins everything into <out_dir>/SaigonBite_Part3_Demo.mp4 (1440 x 900, H.264).
"""
import json
import pathlib
import shutil
import subprocess
import sys

from playwright.sync_api import sync_playwright

BASE = sys.argv[1].rstrip("/")
OUT = pathlib.Path(sys.argv[2]); OUT.mkdir(parents=True, exist_ok=True)
# the closing card shows the counts of the final test run (facts.json from build_part3.py), never typed numbers
FACTS = json.loads(pathlib.Path(sys.argv[3]).read_text(encoding="utf-8"))
RAW = OUT / "raw"
shutil.rmtree(RAW, ignore_errors=True); RAW.mkdir()
W, H = 1440, 900
LOGO = pathlib.Path(__file__).resolve().parents[2] / "design/brand/logo-horizontal-white.png"
TDTU = pathlib.Path(__file__).resolve().parents[2] / "design/brand/tdtu-logo.png"

OVERLAY = r"""
(() => {
  const css = `#__cap{position:fixed;left:0;right:0;bottom:0;z-index:2147483646;background:rgba(18,38,58,.92);color:#fff;
      font:500 19px/1.35 'Segoe UI',Arial,sans-serif;padding:12px 28px 14px;letter-spacing:.1px;pointer-events:none}
    #__cap b{color:#F5B9A5;font-weight:600}
    #__cur{position:fixed;z-index:2147483647;width:22px;height:22px;margin:-11px 0 0 -11px;border-radius:50%;
      border:2px solid #12263A;background:rgba(228,87,46,.35);pointer-events:none;transition:left .45s ease,top .45s ease}
    #__cur.hit{animation:hit .35s ease}
    @keyframes hit{0%{transform:scale(1)}50%{transform:scale(1.6)}100%{transform:scale(1)}}`;
  function setup() {
    if (document.getElementById('__cap')) return;
    const st = document.createElement('style'); st.textContent = css; document.head.appendChild(st);
    const cap = document.createElement('div'); cap.id = '__cap'; document.body.appendChild(cap);
    const cur = document.createElement('div'); cur.id = '__cur'; document.body.appendChild(cur);
    const t = sessionStorage.getItem('__cap'); cap.innerHTML = t || ''; cap.style.display = t ? 'block' : 'none';
    const p = JSON.parse(sessionStorage.getItem('__cur') || '[720,450]'); cur.style.left = p[0] + 'px'; cur.style.top = p[1] + 'px';
    document.body.style.paddingBottom = '64px';
  }
  window.__setCap = (t) => { sessionStorage.setItem('__cap', t); setup(); const c = document.getElementById('__cap'); c.innerHTML = t; c.style.display = t ? 'block' : 'none'; };
  window.__moveCur = (x, y) => { sessionStorage.setItem('__cur', JSON.stringify([x, y])); setup(); const c = document.getElementById('__cur'); c.style.left = x + 'px'; c.style.top = y + 'px'; };
  window.__hit = () => { const c = document.getElementById('__cur'); c.classList.remove('hit'); void c.offsetWidth; c.classList.add('hit'); };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', setup); else setup();
})();
"""


class Actor:
    def __init__(self, browser, name, lang=None):
        self.name = name
        self.ctx = browser.new_context(viewport={"width": W, "height": H}, base_url=BASE,
                                       record_video_dir=str(RAW / name), record_video_size={"width": W, "height": H})
        if lang:
            self.ctx.add_cookies([{"name": "sb_lang", "value": lang, "url": BASE}])
        self.ctx.add_init_script(OVERLAY)
        self.pg = self.ctx.new_page()
        self.pg.on("dialog", lambda d: d.accept())

    def cap(self, text, wait=0):
        self.caption = text                      # kept until the first real page if the tab is still blank
        if self.pg.url.startswith("http"):
            self.pg.evaluate("t => window.__setCap(t)", text)
        if wait:
            self.pg.wait_for_timeout(wait)

    def go(self, url, wait=1200):
        self.pg.goto(url); self.pg.wait_for_load_state("networkidle")
        if getattr(self, "caption", None):
            self.pg.evaluate("t => window.__setCap(t)", self.caption)
        self.pg.wait_for_timeout(wait)

    def point(self, sel, wait=650):
        el = self.pg.locator(sel).first
        el.scroll_into_view_if_needed(); self.pg.wait_for_timeout(250)
        b = el.bounding_box()
        self.pg.evaluate("([x, y]) => window.__moveCur(x, y)", [b["x"] + b["width"] / 2, b["y"] + b["height"] / 2])
        self.pg.wait_for_timeout(wait)
        return el

    def click(self, sel, wait=1100):
        el = self.point(sel)
        self.pg.evaluate("() => window.__hit()"); self.pg.wait_for_timeout(200)
        el.click(); self.pg.wait_for_load_state("networkidle"); self.pg.wait_for_timeout(wait)

    def type(self, sel, text, wait=500):
        el = self.point(sel, 450)
        el.click(); el.fill(""); el.press_sequentially(text, delay=70); self.pg.wait_for_timeout(wait)

    def scroll(self, y, wait=1200):
        self.pg.evaluate("y => window.scrollTo({top: y, behavior: 'smooth'})", y); self.pg.wait_for_timeout(wait)

    def login(self, who, pw):
        self.go("/account/login", 600)
        self.type("#identifier", who); self.type("#password", pw)
        self.click("[data-testid=login]", 1200)

    def close(self):
        video = self.pg.video
        self.ctx.close()
        return pathlib.Path(video.path())


def add(a, item, times=1):
    for _ in range(times):
        a.click(f".dish[data-item='{item}'] button", 700)


segments = []   # (kind, value): ("card", (title, subtitle)) or ("video", path)

with sync_playwright() as p:
    b = p.chromium.launch(channel="msedge")

    # ---------------- UC1, Local Customer
    segments.append(("card", ("UC1 · Place and Manage Orders", "Owner: Lê Xuân Khánh (524H0055) · Local Customer pays cash on delivery")))
    c = Actor(b, "1-local")
    c.cap("<b>UC1 · Local Customer</b> signs in with a Vietnamese mobile number")
    c.login("0912345678", "Customer@2026")
    c.cap("<b>Create</b> · hubs near Landmark 81 with distance and load: Quiet below 30 % gets 10 % off (BR7), Full from 90 % is refused (BR8)", 3200)
    c.click("[data-testid=open-TD]", 1000)
    c.cap("<b>Create</b> · Hub TD menu: 2 × Phở bò tái, gỏi cuốn, bánh mì – item subtotal S = 200,000 ₫")
    add(c, "Phở bò tái", 2); add(c, "Gỏi cuốn tôm thịt"); add(c, "Bánh mì thịt nướng")
    c.pg.wait_for_timeout(1200)
    c.click("[data-testid=go-checkout]", 1500)
    c.cap("<b>Checkout</b> · every price line with its rule, in BR10 order: Quiet Kitchen −20,000 · delivery 3.2 km 25,000 · total <b>205,000 ₫</b>", 4200)
    c.scroll(380, 800)
    c.cap("<b>BR13</b> · Apple Pay and PayPal belong to tourists and are locked; the Local Customer pays by cash on delivery", 2600)
    c.click(".pay[data-method=CashOnDelivery] label", 600)
    c.click("[data-testid=place-order]", 1500)
    local_code = c.pg.text_content("h1 .mono").strip()
    local_url = c.pg.url
    c.cap(f"<b>Read</b> · order {local_code} is Placed; the page keeps the status history and the price snapshot (BR17)", 3800)
    c.click("[data-testid=edit-order]", 1000)
    c.cap("<b>Update</b> · while the order is Placed it can be edited; the price is recomputed from the snapshot, not from the current time")
    qty = c.point("[data-testid^=qty-] >> nth=0")
    qty.fill(""); qty.press_sequentially("3", delay=80); c.pg.wait_for_timeout(500)
    c.click("button[value=preview]", 1800)
    c.cap("<b>Update</b> · new total shown before saving; then Save changes", 2200)
    c.click("[data-testid=save-edit]", 2200)
    c.cap("<b>Delete</b> · a second order, placed and then cancelled while still Placed (BR16)")
    c.go("/hubs", 500); c.click("[data-testid=open-TD]", 600)
    add(c, "Cơm tấm sườn", 2)
    c.click("[data-testid=go-checkout]", 900)
    c.click(".pay[data-method=CashOnDelivery] label", 400); c.click("[data-testid=place-order]", 1200)
    c.click("[data-testid=cancel-order]", 2000)
    c.cap("<b>Delete</b> · the order is Cancelled and keeps its history; an online payment would be refunded in full (FR23)", 3000)
    segments.append(("video", c.close()))

    # ---------------- admin turns rain on
    a = Actor(b, "2-admin-rain", lang="en")
    a.cap("<b>Admin</b> turns on the heavy-rain flag; new orders get +10,000 ₫ (BR5)")
    a.login("admin@saigonbite.vn", "Admin@2026")
    a.click("[data-testid=rain-toggle]", 1800)
    segments.append(("video", a.close()))

    # ---------------- Foreign Tourist with PayPal
    segments.append(("card", ("Tier 4 (a) · payment gateway", "Foreign Tourist with PayPal (simulated approval) · the live VNPay Sandbox runs on the hosted app · owner 524H0055")))
    t = Actor(b, "3-tourist")
    t.cap("<b>Foreign Tourist</b> signs in with an e-mail address (registered with passport and nationality, BR18)")
    t.login("emma.wilson@example.com", "Customer@2026")
    t.click("[data-testid=open-TD]", 800)
    t.cap("Poke cá hồi × 2, salad, orange juice – S = 320,000 ₫")
    add(t, "Poke cá hồi", 2); add(t, "Salad gà nướng"); add(t, "Nước cam tươi")
    t.click("[data-testid=go-checkout]", 1200)
    t.cap("Voucher <b>WELCOME10</b>: 10 % of (S − Q), capped at 30,000 (BR9)")
    t.type("[data-testid=voucher-input]", "WELCOME10"); t.click("[data-testid=voucher-apply]", 1500)
    t.cap("S 320,000 − Q 32,000 − V 28,800 · delivery free from 300,000 (BR6) · rain +10,000 · rounded once → <b>269,000 ₫</b>", 4500)
    t.scroll(380, 800)
    t.cap("<b>BR13</b> · MoMo, VNPay and ZaloPay are for Local Customers; the tourist chooses PayPal", 2400)
    t.click(".pay[data-method=PayPal] label", 500)
    t.click("[data-testid=place-order]", 1800)
    if "simulate" in t.pg.url:
        t.cap("PayPal buyer approval – <b>simulated page</b>: we have no PayPal sandbox keys; the live gateway is VNPay Sandbox on the hosted app", 3800)
        t.click("[data-testid=paypal-approve]", 1800)
    else:
        t.cap("PayPal sandbox – the buyer approves the payment", 3500)
    t.cap("Back in SaigonBite: the payment is <b>captured</b> and the capture ID is stored on the order (FR36)", 4000)
    segments.append(("video", t.close()))

    a = Actor(b, "4-admin-rain-off", lang="en")
    a.login("admin@saigonbite.vn", "Admin@2026"); a.cap("Admin turns the heavy-rain flag off again", 600)
    a.click("[data-testid=rain-toggle]", 1200)
    segments.append(("video", a.close()))

    # ---------------- kitchen, assignment, shipper (supporting use case F)
    segments.append(("card", ("Kitchen, shipper and the order state machine", "Every status change is checked by OrderStateMachine in the business layer (BR15)")))
    k = Actor(b, "5-kitchen", lang="en")
    k.login("kitchen.td@saigonbite.vn", "Staff@2026")
    k.cap(f"<b>Kitchen staff of Hub TD</b> · order {local_code}: confirm, start cooking, mark ready", 1800)
    for step in ("confirm", "prepare", "ready"):
        k.click(f"[data-testid={step}-{local_code}]", 1300)
    k.cap("The board updates; each move adds one row to the status history (NFR6)", 2200)
    segments.append(("video", k.close()))

    a = Actor(b, "6-assign", lang="en")
    a.login("admin@saigonbite.vn", "Admin@2026")
    a.go("/admin/orders?status=Ready", 800)
    a.cap(f"<b>Admin</b> assigns an available shipper to the Ready order {local_code} (A-01)", 1500)
    a.point(f"tr[data-order={local_code}] select")
    a.pg.select_option(f"tr[data-order={local_code}] select", label="Phạm Văn An"); a.pg.wait_for_timeout(700)
    a.click(f"[data-testid=assign-{local_code}]", 1500)
    segments.append(("video", a.close()))

    s = Actor(b, "7-shipper", lang="en")
    s.login("shipper.an@saigonbite.vn", "Staff@2026")
    s.cap("<b>Shipper</b> picks up the order: Ready → Out for Delivery", 800)
    s.click(f"[data-testid=pickup-{local_code}]", 1300)
    s.cap("<b>BR14</b> · a COD order can be Delivered only after the shipper confirms the cash", 1800)
    s.click(f"[data-testid=cash-{local_code}]", 1200)
    s.click(f"[data-testid=deliver-{local_code}]", 1500)
    segments.append(("video", s.close()))

    c = Actor(b, "8-customer-delivered")
    c.login("0912345678", "Customer@2026")
    c.go(local_url.replace(BASE, ""), 800)
    c.cap("The customer sees <b>Delivered</b> and the payment <b>Paid</b>, with the full history", 2500)
    c.scroll(500, 2500)
    segments.append(("video", c.close()))

    # ---------------- UC2
    segments.append(("card", ("UC2 · Manage Hubs & Capacity", "Owner: Ngô Bình Minh (524H0169) · full CRUD on hubs, load rules BR7 and BR8")))
    m = Actor(b, "9-uc2", lang="en")
    m.login("admin@saigonbite.vn", "Admin@2026")
    m.go("/admin/hubs", 800)
    m.cap("<b>UC2 · Read</b> · each hub with its capacity, active orders and load = (Confirmed + Preparing) ÷ capacity, not rounded (A-06)", 4200)
    m.click("[data-testid=new-hub]", 900)
    m.cap("<b>Create</b> · a new hub in Nhà Bè; first try capacity 0")
    code = "NB"
    m.type("input[name=Code]", code); m.type("input[name=Name]", "Hub NB · Nhà Bè"); m.type("input[name=District]", "Nhà Bè")
    m.type("input[name=Address]", "12 Nguyễn Hữu Thọ, Phước Kiển")
    m.type("[data-testid=capacity]", "0")
    m.click("input[name=BrandIds] >> nth=0", 400)
    m.click("[data-testid=save-hub]", 1200)
    m.cap("<b>FR5</b> · refused: the capacity must be a positive whole number", 2600)
    m.type("[data-testid=capacity]", "12")
    m.click("[data-testid=save-hub]", 1400)
    m.cap("<b>Create</b> · saved; the hub is active and offered to customers within 8 km", 2400)
    m.cap("<b>Update</b> · capacity 12 → 15; the discount and protection rules use the new value at once")
    m.type("[data-testid=capacity]", "15"); m.click("[data-testid=save-hub]", 2000)
    m.cap("<b>Delete</b> · deactivate the new hub: a soft-delete, the row stays for history and R2 (FR24)")
    m.click("[data-testid=deactivate]", 1600)
    m.go("/admin/hubs", 1500)
    m.click("[data-testid=edit-D1]", 900)
    m.cap("Hub D1 is at 92 % with orders in progress …")
    m.click("[data-testid=deactivate]", 1500)
    m.cap("<b>A-07</b> · … so deactivation is refused until its orders are finished", 3500)
    segments.append(("video", m.close()))

    # ---------------- dashboard and reports
    segments.append(("card", ("Tier 4 (b) dashboard and the two reports", "R1 Revenue (owner 524H0055) · R2 Hub Utilization and the dashboard (owner 524H0169)")))
    r = Actor(b, "10-reports", lang="en")
    r.login("admin@saigonbite.vn", "Admin@2026")
    r.go("/admin", 1500)
    r.cap("<b>Tier 4 (b) dashboard</b> · KPIs, 14-day revenue, live hub load refreshed every 15 s, heavy-rain switch (FR37)", 4000)
    r.scroll(520, 3000)
    r.go("/admin/reports/revenue", 1000)
    r.cap("<b>R1 Revenue</b> · by brand category and by payment method; Cancelled and Failed orders excluded (FR25)", 4200)
    r.scroll(600, 3000)
    r.go("/admin/reports/utilization", 1000)
    r.cap("<b>R2 Hub Utilization</b> · orders handled, average preparation time, current load, Quiet Kitchen discounts; inactive Hub GV kept (FR26)", 5200)
    segments.append(("video", r.close()))
    b.close()


# ---------------------------------------------------------------- title cards and assembly
def card_png(title, subtitle, path, big=False):
    html = f"""<!doctype html><html><head><meta charset="utf-8"><style>
    body{{margin:0;width:{W}px;height:{H}px;background:#12263A;color:#fff;font-family:'Segoe UI',Arial,sans-serif;
         display:flex;flex-direction:column;justify-content:center;padding:0 110px;box-sizing:border-box}}
    .logos{{display:flex;gap:28px;align-items:center;margin-bottom:46px}}
    .tdtu{{background:#fff;border-radius:10px;padding:8px 12px}} .tdtu img{{height:64px;display:block}}
    .sb{{height:78px}}
    h1{{font-size:{56 if big else 50}px;margin:0 0 18px;font-weight:700}}
    p{{font-size:25px;margin:0;color:#D5DEE7;max-width:1100px;line-height:1.4}}
    .k{{color:#F5B9A5;font-weight:700;letter-spacing:2px;font-size:17px;margin-bottom:16px}}
    </style></head><body><div class="logos"><div class="tdtu"><img src="{TDTU.as_uri()}"></div><img class="sb" src="{LOGO.as_uri()}"></div>
    <div class="k">TEAM G7 · SOFTWARE ENGINEERING · SEM01_2627</div><h1>{title}</h1><p>{subtitle}</p></body></html>"""
    tmp = path.with_suffix(".html"); tmp.write_text(html, encoding="utf-8")
    with sync_playwright() as p:
        br = p.chromium.launch(channel="msedge"); pg = br.new_page(viewport={"width": W, "height": H})
        pg.goto(tmp.as_uri()); pg.wait_for_timeout(300); pg.screenshot(path=str(path)); br.close()
    tmp.unlink()


def ff(*args):
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", *args], check=True)


ENC = ["-c:v", "libx264", "-preset", "medium", "-crf", "20", "-pix_fmt", "yuv420p", "-r", "30", "-an"]
parts = []
intro = [("card", ("SaigonBite · Final Product Demo", "Cloud-kitchen food delivery for Ho Chi Minh City · Part 3 · Tier 4: VNPay Sandbox, "
                   "admin dashboard, Playwright tests"))]
outro = [("card", (f"{FACTS['unit_pass']} of {FACTS['unit_total']} unit tests · {FACTS['e2e_pass']} of {FACTS['e2e_total']} Playwright tests passed",
                   "Source: github.com/bminhnemhoi/saigonbite-g7 (tag v1.0.0) · Live: saigonbite-g7.somee.com"))]
for i, (kind, val) in enumerate(intro + segments + outro):
    out = OUT / f"part{i:02d}.mp4"
    if kind == "card":
        png = OUT / f"card{i:02d}.png"; card_png(*val, png, big=(i == 0))
        ff("-loop", "1", "-t", "4.5" if i == 0 else "3.5", "-i", str(png), "-vf", f"scale={W}:{H},fade=t=in:st=0:d=0.4", *ENC, str(out))
        png.unlink()
    else:
        ff("-i", str(val), "-vf", f"scale={W}:{H}:force_original_aspect_ratio=decrease,pad={W}:{H}:(ow-iw)/2:(oh-ih)/2:color=white", *ENC, str(out))
    parts.append(out)
lst = OUT / "parts.txt"
lst.write_text("".join(f"file '{p.name}'\n" for p in parts), encoding="utf-8")
final = OUT / "SaigonBite_Part3_Demo.mp4"
ff("-f", "concat", "-safe", "0", "-i", str(lst), "-c", "copy", "-movflags", "+faststart", str(final))
for p in parts:
    p.unlink()
lst.unlink()
shutil.rmtree(RAW, ignore_errors=True)
dur = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(final)], capture_output=True, text=True).stdout.strip()
print("video:", final, f"{float(dur):.0f} s")
