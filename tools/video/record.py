"""Record all app scenes in one continuous screencast. Beat start times are logged so narration can be placed exactly."""
import asyncio, json, os, re, sys, time
from playwright.async_api import async_playwright
from rec import Rec, CURSOR_JS

B = "http://localhost:5095"
D = json.load(open("../audio/durations.json"))
GAP = 0.5
ONLY = sys.argv[1:] or None
S = {}   # state shared between scenes


async def main():
    async with async_playwright() as p:
        br = await p.chromium.launch(channel="msedge")
        ctx = await br.new_context(base_url=B, viewport={"width": 1920, "height": 1080}, locale="vi-VN")
        await ctx.add_init_script(CURSOR_JS)
        pg = await ctx.new_page()
        pg.on("dialog", lambda d: asyncio.ensure_future(d.accept()))
        hctx = await br.new_context(base_url=B, viewport={"width": 1280, "height": 900})
        hp = await hctx.new_page()
        hp.on("dialog", lambda d: asyncio.ensure_future(d.accept()))
        r = Rec(pg, os.environ.get("RECDIR", "../rec/app"))

        async def idle():
            try: await pg.wait_for_load_state("networkidle", timeout=15000)
            except Exception: pass

        async def beat(sid, i, fn=None):
            r.mark(scene=sid, beat=i, ev="beat")
            t0 = time.time()
            if fn: await fn()
            left = t0 + D[sid][i] + GAP - time.time()
            if left > 0: await asyncio.sleep(left)
            else: print(f"  {sid}.{i}: action longer than narration by {-left:.1f}s")

        async def scene(sid, beats):
            print("scene", sid)
            await r.nudge(); r.mark(scene=sid, ev="start"); await asyncio.sleep(0.6)
            for i, fn in enumerate(beats):
                await beat(sid, i, fn)
            await asyncio.sleep(0.3); r.mark(scene=sid, ev="end"); r.save()

        async def switch(role):
            if await pg.locator("[data-testid=grading-switch]").count() == 0:
                await pg.goto("/demo"); await pg.get_by_test_id(f"grade-{role}").click(); await idle(); return
            await pg.evaluate("window.scrollTo(0, 0)"); await asyncio.sleep(0.3)
            item = pg.locator(f"[data-testid=switch-{role}]")
            for attempt in range(3):
                await r.click("[data-testid=grading-switch]", wait_load=False, pause=0.3)
                try:
                    await item.wait_for(state="visible", timeout=2500); break
                except Exception:
                    print("  dropdown not open, retry")
            await asyncio.sleep(0.4)
            await r.click(f"[data-testid=switch-{role}]")
            label = {"tourist": ("Khách du lịch", "Foreign tourist"), "local": ("Khách nội địa", "Local customer"),
                     "admin": ("Quản trị", "Admin"), "kitchen": ("Bếp", "Kitchen"), "shipper": ("Shipper", "Shipper")}[role]
            cur = (await pg.locator(".grading-role strong").first.inner_text()).strip() if await pg.locator(".grading-role strong").count() else ""
            if not any(cur.startswith(l) for l in label):
                print("  ! switch to", role, "not confirmed; using /demo")
                await pg.goto("/demo"); await pg.get_by_test_id(f"grade-{role}").click(); await idle()

        async def lang(code):
            await r.click(f".sb-lang a[href^='/lang/{code}']")

        async def add(*items):
            for it in items:
                await r.click(f".dish[data-item='{it}'] button", pause=0.15)

        async def hidden(role):
            await hp.goto("/demo"); await hp.get_by_test_id(f"grade-{role}").click(); await hp.wait_for_load_state("networkidle")

        async def code_of():
            return (await pg.text_content("h1 .mono")).strip()

        row = lambda tid: f".sum-row:has([data-testid={tid}])"

        await pg.goto("/demo"); await idle()
        await r.start()

        # ---------------- s04 local order
        async def b0():
            await asyncio.sleep(0.8); await r.hl("[data-testid=grade-local]", 1600)
            await r.click("[data-testid=grade-local]")
        async def b1():
            await asyncio.sleep(0.5)
            await r.hl("[data-hub=TD]", 3800); await r.hl("[data-hub=D1]", 2600); await r.hl("[data-hub=Q7]", 2600)
        async def b2():
            await r.scroll_top(0.6); await r.click("[data-testid=open-TD]"); await asyncio.sleep(0.6)
            await add("Phở bò tái", "Phở bò tái", "Gỏi cuốn tôm thịt", "Bánh mì thịt nướng")
            await r.click("[data-testid=go-checkout]")
        async def b3():
            await r.hl(row("S"), 1700); await r.hl(row("Q"), 2400); await r.hl(row("D"), 2600)
            await r.hl(f"{row('R')}, {row('R2')}", 2300); await r.hl(".sum-total", 3000)
        async def b4():
            await r.hl(".pay[data-method=ApplePay], .pay[data-method=PayPal]", 2800)
            await r.click(".pay[data-method=CashOnDelivery] label", wait_load=False)
            await r.click("[data-testid=place-order]")
            S["A_url"] = pg.url; S["A"] = await code_of()
        async def b5():
            await r.hl("[data-testid=status]", 1800)
            await r.hl("[data-testid=breakdown] .d-flex.small", 3000); await r.hl(".sum-total", 2000)
        if not ONLY or "s04" in ONLY:
            await scene("s04", [b0, b1, b2, b3, b4, b5])

        # ---------------- s05 tourist
        async def t0():
            await r.scroll_top(0.4); await switch("tourist")
            if "/hubs" not in pg.url: await pg.goto("/hubs"); await idle()
            await lang("en")
        async def t1():
            await r.click("[data-testid=open-TD]"); await asyncio.sleep(0.4)
            await add("Poke cá hồi", "Poke cá hồi", "Salad gà nướng", "Nước cam tươi")
            await r.click("[data-testid=go-checkout]")
        async def t2():
            await r.type("[data-testid=voucher-input]", "WELCOME10"); await r.click("[data-testid=voucher-apply]")
            await r.hl(row("V"), 2000); await r.hl(row("D"), 2200); await r.hl(".sum-total", 2200)
        async def t3():
            await r.hl(".pay[data-method=ApplePay], .pay[data-method=PayPal]", 2600)
            await r.hl(".pay[data-method=MoMo], .pay[data-method=VnPay], .pay[data-method=ZaloPay]", 2600)
            await r.click(".pay[data-method=PayPal] label", wait_load=False)
            await r.click("[data-testid=place-order]")
            await asyncio.sleep(0.6); await r.hl(".alert, [data-testid=paypal-sim]", 2200)
        async def t4():
            await r.click("[data-testid=paypal-approve]")
            await r.hl("[data-testid=capture-id]", 2400)
        if not ONLY or "s05" in ONLY:
            await scene("s05", [t0, t1, t2, t3, t4])

        # ---------------- s06 edit, cancel with refund
        async def e0():
            await switch("local"); await lang("vi")
            await pg.goto(S["A_url"]); await idle(); await asyncio.sleep(0.5)
            await r.hl("[data-testid=status]", 1500)
            await r.click("[data-testid=edit-order]"); await asyncio.sleep(0.4)
            await r.type("div.border-bottom:has-text('Phở bò tái') input.qty-input", "3")
        async def e1():
            await r.click("button[value=preview]")
            await r.hl(row("Q"), 2600); await r.hl("[data-testid=breakdown] .d-flex.small", 3000)
        async def e2():
            await r.click("[data-testid=save-edit]"); await asyncio.sleep(0.4); await r.hl(".sum-total", 2200)
        async def e3():
            await r.click("a[href='/hubs'], [data-testid=cart-link]") if False else None
            await pg.goto("/hubs"); await idle()
            await r.click("[data-testid=open-TD]"); await add("Phở bò tái", "Phở bò tái")
            await r.click("[data-testid=go-checkout]")
            await r.click(".pay[data-method=VnPay] label", wait_load=False); await r.click("[data-testid=place-order]")
            S["B_url"] = pg.url
            await r.hl("[data-testid=payment-status]", 2200)
        async def e4():
            await r.click("[data-testid=cancel-order]"); await asyncio.sleep(0.5)
            await r.hl("[data-testid=status]", 1500); await r.hl("[data-testid=payment-status]", 2800)
        if not ONLY or "s06" in ONLY:
            await scene("s06", [e0, e1, e2, e3, e4])

        # ---------------- s07 lifecycle across roles + rejected transition
        A = lambda: S["A"]
        async def l0():
            await pg.goto(S["A_url"]); await idle(); await asyncio.sleep(0.5)
            await r.hl("[data-testid=grade-next-role]", 1800); await r.click("[data-testid=grade-next-role]")
        async def l1():
            for step in ("confirm", "prepare", "ready"):
                await r.hl(f"[data-order='{A()}'], [data-testid={step}-{A()}]", 900, wait=0.9)
                await r.click(f"[data-testid={step}-{A()}]"); await asyncio.sleep(0.5)
        async def l2():
            await r.click("[data-testid=grade-next-assignment]")
            await r.hl(f"tr[data-order='{A()}']", 2000)
            await r.click(f"[data-testid=assign-{A()}]")
        async def l3():
            await r.click("[data-testid=grade-next-shipper]")
            await r.click(f"[data-testid=pickup-{A()}]")
            await r.hl(f"[data-testid=deliver-{A()}]", 2600)
            await r.click(f"[data-testid=cash-{A()}]"); await r.click(f"[data-testid=deliver-{A()}]")
        async def l4():
            await r.click("[data-testid=grade-next-customer]")
            await r.hl("[data-testid=status]", 1500); await r.hl("[data-testid=timeline]", 2800)
            # off-camera: the same demo customer places order C in another browser
            await hidden("local"); await hp.goto("/hubs"); await hp.click("[data-testid=open-TD]")
            for _ in range(2):
                await hp.click(".dish[data-item='Phở bò tái'] button"); await hp.wait_for_load_state("networkidle")
            await hp.click("[data-testid=go-checkout]"); await hp.wait_for_load_state("networkidle")
            await hp.click(".pay[data-method=CashOnDelivery] label"); await hp.click("[data-testid=place-order]")
            await hp.wait_for_load_state("networkidle")
            S["C_url"] = hp.url; S["C"] = (await hp.text_content("h1 .mono")).strip()
        async def l5():
            await pg.goto(S["C_url"]); await idle(); await asyncio.sleep(0.4)
            await r.hl("[data-testid=status]", 1600); await r.hl("[data-testid=cancel-order]", 1800)
            await hidden("kitchen")
            for step in ("confirm", "prepare"):
                await hp.goto("/kitchen"); await hp.click(f"[data-testid={step}-{S['C']}]"); await hp.wait_for_load_state("networkidle")
        async def l6():
            await r.click("[data-testid=cancel-order]"); await asyncio.sleep(0.4)
            await r.hl("[data-testid=error]", 3000); await r.hl("[data-testid=status]", 2000)
        if not ONLY or "s07" in ONLY:
            await scene("s07", [l0, l1, l2, l3, l4, l5, l6])

        # ---------------- s08 hubs CRUD (UC2)
        async def h0():
            await switch("admin")
            await r.click("a[href='/admin/hubs']")
            await r.hl(".pill.pill-green, .pill.pill-amber, .pill.pill-red", 3800)
            await r.hl("[data-testid=hub-table] tr:has-text('Hub D1')", 2200)
        async def h1():
            await r.click("[data-testid=new-hub]")
            await r.type("input[name=Code]", "NB"); await r.type("input[name=Name]", "Hub NB, Nhà Bè")
            await r.type("input[name=District]", "Nhà Bè"); await r.type("input[name=Address]", "12 Nguyễn Hữu Thọ, Phước Kiển")
            await r.type("[data-testid=capacity]", "0")
            await r.click("input[name=BrandIds] >> nth=0", wait_load=False)
            await r.click("[data-testid=save-hub]"); await r.hl("[data-testid=error]", 2200)
        async def h2():
            await r.type("[data-testid=capacity]", "12"); await r.click("[data-testid=save-hub]")
            await r.hl("[data-testid=hub-load]", 2200)
        async def h3():
            await r.type("[data-testid=capacity]", "15"); await r.click("[data-testid=save-hub]")
            await r.hl("[data-testid=capacity]", 2000)
        async def h4():
            await r.click("[data-testid=deactivate]")
            await pg.goto("/admin/hubs"); await idle(); await asyncio.sleep(0.3)
            await r.hl("tr[data-hub=NB], [data-testid=hub-table] tr:has-text('Hub NB')", 2800)
        async def h5():
            await r.click("[data-testid=edit-D1]"); await asyncio.sleep(0.3)
            await r.hl(".cardx:has([data-testid=deactivate])", 2600)
            await r.click("[data-testid=deactivate]"); await r.hl("[data-testid=error]", 3000)
        if not ONLY or "s08" in ONLY:
            await scene("s08", [h0, h1, h2, h3, h4, h5])

        # ---------------- s09 dashboard + rain
        async def d0():
            await r.click("a[href='/admin']"); await asyncio.sleep(0.4)
            await r.hl(".kpi", 2600); await r.hl("[data-testid=live-load]", 2400)
            await r.hl(".cardx:has-text('Cơ cấu thanh toán')", 2200)
        async def d1():
            await r.scroll_top(0.5)
            await r.click(".report-periods a >> nth=1")
            await r.point("#report-hub"); await pg.select_option("#report-hub", label="Hub TD, Thủ Đức"); await asyncio.sleep(0.6)
            await r.click(".report-filter button.btn-navy"); await r.hl(".kpi", 2000)
        async def d2():
            await r.hl(".cardx:has([data-testid=rain-toggle])", 2200)
            await r.click("[data-testid=rain-toggle]"); await asyncio.sleep(0.3)
            await r.hl("[data-testid=rain-state]", 2000)
        async def d3():
            await r.scroll_top(0.4); await switch("local")
            if "/hubs" not in pg.url: await pg.goto("/hubs"); await idle()
            await r.click("[data-testid=open-TD]"); await add("Phở bò tái", "Phở bò tái")
            await r.click("[data-testid=go-checkout]")
            await r.hl(row("R2"), 2600); await r.hl(".sum-total", 2000)
        if not ONLY or "s09" in ONLY:
            await scene("s09", [d0, d1, d2, d3])
            await hidden("admin"); await hp.goto("/admin")
            if (await hp.text_content("[data-testid=rain-state]")).strip() in ("Đang bật", "On"):
                await hp.click("[data-testid=rain-toggle]"); await hp.wait_for_load_state("networkidle")

        # ---------------- s10 reports
        async def p0():
            await r.scroll_top(0.3); await switch("admin")
            await r.click("a[href='/admin/reports/revenue']"); await asyncio.sleep(0.3)
            await r.hl("[data-testid=r1-category]", 3200); await r.hl("[data-testid=r1-method]", 2600)
            await r.scroll_top(0.5); await r.hl(".kpi:has-text('Không tính'), .kpi:has-text('hủy')", 2000)
        async def p1():
            await r.hl("[data-testid=r1-revenue]", 2200); await r.hl("[data-testid=r1-method]", 2600)
        async def p2():
            await r.scroll_top(0.3); await r.click("a[href='/admin/reports/utilization']"); await asyncio.sleep(0.3)
            await r.hl("[data-testid=r2-table]", 3600); await r.hl("tr[data-hub=GV]", 3000)
        if not ONLY or "s10" in ONLY:
            await scene("s10", [p0, p1, p2])

        await r.stop(); r.save()
        json.dump(S, open(os.environ.get("RECDIR", "../rec/app") + "/state.json", "w"))
        await br.close()

asyncio.run(main())
