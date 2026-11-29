"""Browser checks M-01 to M-04 of the test plan (supporting use cases A, C, E and NFR3).

  python manual_checks.py <base_url> <out_dir>

Run against a fresh demo database (the checks change a price, a voucher and a user). Writes
manual-results.json and one screenshot per check to <out_dir>.
"""
import json
import pathlib
import re
import sys
from datetime import date, timedelta

from playwright.sync_api import sync_playwright

BASE = sys.argv[1].rstrip("/")
OUT = pathlib.Path(sys.argv[2]); OUT.mkdir(parents=True, exist_ok=True)
results = {}


def page(b, w=1440, h=900, lang=None):
    ctx = b.new_context(viewport={"width": w, "height": h}, device_scale_factor=2, base_url=BASE)
    if lang:
        ctx.add_cookies([{"name": "sb_lang", "value": lang, "url": BASE}])
    return ctx, ctx.new_page()


def login(pg, who, pw):
    pg.goto("/account/login"); pg.fill("#identifier", who); pg.fill("#password", pw)
    pg.click("[data-testid=login]"); pg.wait_for_load_state("networkidle")


def save_row(pg, row):
    row.locator("button").last.click(); pg.wait_for_load_state("networkidle")


with sync_playwright() as p:
    b = p.chromium.launch(channel="msedge")
    actx, admin = page(b, lang="en")
    login(admin, "admin@saigonbite.vn", "Admin@2026")

    # M-01 menu item price and availability (FR29, BR12)
    admin.goto("/admin/menu")
    row = admin.locator("tr", has_text="Bánh mì thịt nướng").first
    row.locator("input[name=price]").fill("38000"); save_row(admin, row)
    row = admin.locator("tr", has_text="Cơm tấm sườn").first
    row.locator("input[type=checkbox][name=available]").uncheck(); save_row(admin, row)
    cctx, cust = page(b)
    login(cust, "0912345678", "Customer@2026")
    cust.click("[data-testid=open-TD]"); cust.wait_for_load_state("networkidle")
    banh_mi = cust.locator(".dish[data-item='Bánh mì thịt nướng']").inner_text()
    com_tam = cust.locator(".dish[data-item='Cơm tấm sườn']")
    sold_out = com_tam.locator("button").count() == 0 and any(w in com_tam.inner_text() for w in ("Hết món", "Sold out"))
    com_tam.scroll_into_view_if_needed(); cust.screenshot(path=str(OUT / "M-01.png"))
    price_ok = bool(re.search(r"38[.,]000", banh_mi))
    results["M-01"] = {"pass": price_ok and sold_out,
                       "actual": f"Menu shows {'38,000' if price_ok else 'old price'}; Cơm tấm sườn {'shown as Hết món (Sold out), no Add button' if sold_out else 'still orderable'}"}

    # M-02 vouchers (FR30, BR9)
    admin.goto("/admin/vouchers")
    form = admin.locator("form[action='/admin/vouchers']")
    form.locator("input[name=Code]").fill("TEST20")
    form.locator("select[name=Type]").select_option("Fixed")
    form.locator("input[name=Value]").fill("20000")
    form.locator("input[name=MinSubtotal]").fill("100000")
    form.locator("input[name=ValidFrom]").fill(date.today().isoformat())
    form.locator("input[name=ValidTo]").fill((date.today() + timedelta(days=30)).isoformat())
    form.locator("input[type=checkbox][name=IsActive]").check()
    form.locator("button[type=submit], button").last.click(); admin.wait_for_load_state("networkidle")
    admin.locator("tr", has_text="WELCOME10").first.locator("form button").click(); admin.wait_for_load_state("networkidle")
    admin.screenshot(path=str(OUT / "M-02-admin.png"))
    for name, times in (("Phở bò tái", 2), ("Gỏi cuốn tôm thịt", 2)):
        for _ in range(times):
            cust.locator(f".dish[data-item='{name}'] button").click(); cust.wait_for_load_state("networkidle")
    cust.click("[data-testid=go-checkout]"); cust.wait_for_load_state("networkidle")
    cust.fill("[data-testid=voucher-input]", "WELCOME10"); cust.click("[data-testid=voucher-apply]"); cust.wait_for_load_state("networkidle")
    problem = cust.locator("[data-testid=voucher-problem]")
    refused = problem.count() > 0
    refused_text = problem.inner_text().strip() if refused else ""
    cust.fill("[data-testid=voucher-input]", "TEST20"); cust.click("[data-testid=voucher-apply]"); cust.wait_for_load_state("networkidle")
    v = cust.text_content("[data-testid=V]") or ""
    cust.screenshot(path=str(OUT / "M-02.png"), full_page=True)
    applied = bool(re.search(r"20[.,]000", v))
    results["M-02"] = {"pass": refused and applied,
                       "actual": f"WELCOME10 refused ({refused_text[:60]}); TEST20 gives V = {v.strip().lstrip('−-')}"}
    cctx.close()

    # M-03 deactivate a customer (FR31, FR24)
    admin.goto("/admin/users")
    admin.locator("tr", has_text="0901234561").first.locator("form button").click(); admin.wait_for_load_state("networkidle")
    status = admin.locator("tr", has_text="0901234561").first.inner_text()
    xctx, x = page(b)
    login(x, "0901234561", "Customer@2026")
    blocked = "/account/login" in x.url and x.locator("[data-testid=error]").count() > 0
    err = x.locator("[data-testid=error]").inner_text().strip() if blocked else ""
    x.screenshot(path=str(OUT / "M-03.png"))
    xctx.close()
    kept = "Inactive" in status
    results["M-03"] = {"pass": blocked and kept, "actual": f"Sign-in refused ({err[:50]}); row kept as Inactive" if blocked and kept else "Not blocked"}
    actx.close()

    # M-04 390 px and EN/VI on every customer page (NFR3)
    widths, switched = [], []
    for lang in ("vi", "en"):
        mctx, m = page(b, 390, 844)
        login(m, "emma.wilson@example.com", "Customer@2026")
        m.goto(f"/lang/{lang}?back=/hubs"); m.wait_for_load_state("networkidle")   # the EN/VI switch in the header
        m.click("[data-testid=open-TD]"); m.wait_for_load_state("networkidle")
        menu_url = m.url
        m.locator(".dish[data-item='Poke cá hồi'] button").click(); m.wait_for_load_state("networkidle")
        for path in ("/", "/hubs", menu_url.replace(BASE, ""), "/checkout", "/orders", "/account/login", "/account/register?type=tourist"):
            m.goto(path); m.wait_for_load_state("networkidle")
            widths.append((lang, path, m.evaluate("document.documentElement.scrollWidth")))
            switched.append(m.evaluate("document.documentElement.lang"))
        if lang == "en":
            m.goto("/checkout"); m.screenshot(path=str(OUT / "M-04.png"), full_page=False)
        mctx.close()
    wide = [w for w in widths if w[2] > 390]
    langs = sorted(set(switched))
    results["M-04"] = {"pass": not wide and langs == ["en", "vi"],
                       "actual": f"{len(widths)} page views, widest {max(w[2] for w in widths)} px; html lang = {', '.join(langs)}"}
    b.close()

(OUT / "manual-results.json").write_text(json.dumps(results, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps(results, ensure_ascii=False, indent=2))
