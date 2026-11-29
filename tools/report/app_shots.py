"""Screenshots of the running app for the Part 3 report and slides (design/part3/screens).

  python app_shots.py <out_dir> [base_url]

Run it against a fresh database with the demo clock at 15:00 (finalize_part3.ps1 does this), so the worked examples
come out as in the specification: 205,000 for the Local Customer and 269,000 for the Foreign Tourist with rain on.
It walks one real order through the whole lifecycle: checkout, edit, kitchen, shipper assignment, delivery.
"""
import pathlib
import sys

from playwright.sync_api import sync_playwright

OUT = pathlib.Path(sys.argv[1]); OUT.mkdir(parents=True, exist_ok=True)
BASE = (sys.argv[2] if len(sys.argv) > 2 else "http://localhost:5080").rstrip("/")
errors = []


def ctx_page(b, w=1440, h=900, scale=2):
    ctx = b.new_context(viewport={"width": w, "height": h}, device_scale_factor=scale, base_url=BASE)
    pg = ctx.new_page()
    pg.on("response", lambda r: r.status >= 500 and errors.append(f"{r.status} {r.url}"))
    return ctx, pg


def login(pg, who, pw):
    pg.goto("/account/login"); pg.fill("#identifier", who); pg.fill("#password", pw)
    pg.click("[data-testid=login]"); pg.wait_for_load_state("networkidle")


def shot(pg, name, full=False):
    pg.screenshot(path=str(OUT / f"{name}.png"), full_page=full)


def add(pg, item, times=1):
    for _ in range(times):
        pg.click(f".dish[data-item='{item}'] button"); pg.wait_for_load_state("networkidle")


with sync_playwright() as p:
    b = p.chromium.launch(channel="msedge")

    ctx, pg = ctx_page(b)
    pg.goto("/"); pg.wait_for_timeout(600); shot(pg, "p3-landing")
    pg.goto("/account/login"); shot(pg, "p3-login")
    pg.goto("/account/register?type=tourist"); shot(pg, "p3-register-tourist")
    ctx.close()

    # Local customer: UC1 create, read, update
    ctx, pg = ctx_page(b)
    login(pg, "0912345678", "Customer@2026"); shot(pg, "p3-hubs")
    pg.click("[data-testid=open-TD]"); pg.wait_for_load_state("networkidle")
    add(pg, "Phở bò tái", 2); add(pg, "Gỏi cuốn tôm thịt"); add(pg, "Bánh mì thịt nướng")
    pg.goto("/hubs/" + pg.url.split("/hubs/")[1].split("/")[0] + "/menu"); shot(pg, "p3-menu")
    pg.click("[data-testid=go-checkout]"); pg.wait_for_load_state("networkidle"); shot(pg, "p3-checkout-local", full=True)
    pg.click(".pay[data-method=CashOnDelivery] label"); pg.click("[data-testid=place-order]"); pg.wait_for_load_state("networkidle")
    local_url = pg.url; local_code = (pg.text_content("h1 .mono") or "").strip()
    shot(pg, "p3-tracking-placed", full=True)
    pg.goto(local_url + "/edit"); pg.fill("[data-testid^=qty-] >> nth=0", "3"); pg.click("button[value=preview]"); pg.wait_for_load_state("networkidle")
    shot(pg, "p3-edit-order", full=True)
    ctx.close()

    # Admin: rain on for the tourist example
    actx, admin = ctx_page(b)
    login(admin, "admin@saigonbite.vn", "Admin@2026")
    admin.click("[data-testid=rain-toggle]"); admin.wait_for_load_state("networkidle")

    # Tourist: PayPal, 269,000
    ctx, pg = ctx_page(b)
    login(pg, "emma.wilson@example.com", "Customer@2026")
    pg.click("[data-testid=open-TD]"); pg.wait_for_load_state("networkidle")
    add(pg, "Poke cá hồi", 2); add(pg, "Salad gà nướng"); add(pg, "Nước cam tươi")
    pg.click("[data-testid=go-checkout]"); pg.wait_for_load_state("networkidle")
    pg.fill("[data-testid=voucher-input]", "WELCOME10"); pg.click("[data-testid=voucher-apply]"); pg.wait_for_load_state("networkidle")
    pg.click(".pay[data-method=PayPal] label"); shot(pg, "p3-checkout-tourist", full=True)
    pg.click("[data-testid=place-order]"); pg.wait_for_load_state("networkidle"); shot(pg, "p3-paypal-approval")
    if "simulate" in pg.url:
        pg.click("[data-testid=paypal-approve]"); pg.wait_for_load_state("networkidle")
    shot(pg, "p3-paypal-done")
    ctx.close()
    admin.goto("/admin"); admin.click("[data-testid=rain-toggle]"); admin.wait_for_load_state("networkidle")

    # Kitchen: move the local order to Ready
    ctx, pg = ctx_page(b)
    login(pg, "kitchen.td@saigonbite.vn", "Staff@2026"); shot(pg, "p3-kitchen", full=True)
    for step in ("confirm", "prepare", "ready"):
        pg.goto("/kitchen"); pg.click(f"[data-testid={step}-{local_code}]"); pg.wait_for_load_state("networkidle")
    ctx.close()

    # Admin pages (UC2 and reports), shipper assignment
    admin.goto("/admin"); admin.wait_for_timeout(800); shot(admin, "p3-dashboard", full=True)
    admin.goto("/admin/hubs"); shot(admin, "p3-admin-hubs", full=True)
    admin.click("[data-testid=edit-D1]"); admin.wait_for_load_state("networkidle")
    admin.click("[data-testid=deactivate]"); admin.wait_for_load_state("networkidle"); shot(admin, "p3-hub-d1-blocked", full=True)
    admin.goto("/admin/hubs/new"); shot(admin, "p3-hub-new", full=True)
    admin.goto("/admin/orders?status=Ready"); shot(admin, "p3-assign", full=True)
    admin.select_option(f"tr[data-order={local_code}] select", label="Phạm Văn An")
    admin.click(f"[data-testid=assign-{local_code}]"); admin.wait_for_load_state("networkidle")
    admin.goto("/admin/menu"); shot(admin, "p3-admin-menu")
    admin.goto("/admin/vouchers"); shot(admin, "p3-admin-vouchers")
    admin.goto("/admin/users"); shot(admin, "p3-admin-users")
    admin.goto("/admin/reports/revenue"); admin.wait_for_timeout(500); shot(admin, "p3-r1", full=True)
    admin.goto("/admin/reports/utilization"); admin.wait_for_timeout(500); shot(admin, "p3-r2", full=True)

    # Shipper: pick up, confirm cash, deliver
    ctx, pg = ctx_page(b)
    login(pg, "shipper.an@saigonbite.vn", "Staff@2026")
    pg.click(f"[data-testid=pickup-{local_code}]"); pg.wait_for_load_state("networkidle"); shot(pg, "p3-shipper", full=True)
    pg.click(f"[data-testid=cash-{local_code}]"); pg.wait_for_load_state("networkidle")
    pg.click(f"[data-testid=deliver-{local_code}]"); pg.wait_for_load_state("networkidle")
    ctx.close()
    admin.goto("/admin/orders"); admin.click(f"a:has-text('{local_code}')"); admin.wait_for_load_state("networkidle")
    shot(admin, "p3-admin-order-history", full=True)
    actx.close()

    # Customer sees Delivered; mobile views
    ctx, pg = ctx_page(b, 390, 844, 3)
    login(pg, "0912345678", "Customer@2026"); shot(pg, "p3-m-hubs")
    pg.goto(local_url); shot(pg, "p3-m-tracking-delivered", full=True)
    ctx.close()
    b.close()

print("server errors:", errors or "none"); print("order", local_code)
if errors:
    sys.exit(1)
