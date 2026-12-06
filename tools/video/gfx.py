"""Static graphics: frame template, cards, still-scene content (PIL)."""
import os, pathlib
from PIL import Image, ImageDraw, ImageFont, ImageFilter

REPO = pathlib.Path(os.environ.get("SB_REPO", pathlib.Path(__file__).resolve().parents[2]))
FD = pathlib.Path(os.environ["LOCALAPPDATA"]) / "Microsoft/Windows/Fonts"
CREAM, INK, MUTED, BRAND, NAVY, LINE = "#F6F1E7", "#1F2933", "#6B7280", "#B83C0F", "#13202E", "#E3DACB"
W, H = 1920, 1080
CX, CY, CW, CH = 128, 64, 1664, 936


def F(weight, size):
    return ImageFont.truetype(str(FD / f"BeVietnamPro-{weight}.ttf"), size)


def rounded(im, r):
    m = Image.new("L", im.size, 0); ImageDraw.Draw(m).rounded_rectangle([0, 0, im.width - 1, im.height - 1], r, fill=255)
    out = im.convert("RGBA"); out.putalpha(m); return out


def cover(im, w, h):
    k = max(w / im.width, h / im.height); im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    x, y = (im.width - w) // 2, (im.height - h) // 2; return im.crop((x, y, x + w, y + h))


def mark(size):
    return Image.open(REPO / "design/brand/mark-512.png").convert("RGBA").resize((size, size), Image.LANCZOS)


def template(title, owner, out_bg, out_fg):
    """background (with header and shadow) and a foreground mask that rounds the content corners"""
    bg = Image.new("RGB", (W, H), CREAM)
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(sh)
    d.rounded_rectangle([CX, CY + 6, CX + CW, CY + CH + 6], 18, fill=(60, 40, 20, 70))
    sh = sh.filter(ImageFilter.GaussianBlur(10)); bg.paste(sh, (0, 0), sh)
    d = ImageDraw.Draw(bg)
    m = mark(36); bg.paste(m, (CX, 14), m)
    x = CX + 46
    d.text((x, 32), "Saigon", font=F("ExtraBold", 23), fill=INK, anchor="lm"); x += d.textlength("Saigon", font=F("ExtraBold", 23))
    d.text((x, 32), "Bite", font=F("ExtraBold", 23), fill=BRAND, anchor="lm"); x += d.textlength("Bite", font=F("ExtraBold", 23)) + 22
    d.line([x, 20, x, 44], fill=LINE, width=2); x += 22
    d.text((x, 32), title, font=F("SemiBold", 22), fill=INK, anchor="lm"); x += d.textlength(title, font=F("SemiBold", 22)) + 18
    if owner:
        d.text((x, 33), owner, font=F("Regular", 19), fill=MUTED, anchor="lm")
    d.text((CX + CW, 33), "Nhóm G7 · Final · v1.1.0", font=F("Medium", 18), fill=MUTED, anchor="rm")
    bg.save(out_bg)
    fg = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    hole = Image.new("L", (W, H), 0); hd = ImageDraw.Draw(hole)
    hd.rectangle([CX, CY, CX + CW - 1, CY + CH - 1], fill=255); hd.rounded_rectangle([CX, CY, CX + CW - 1, CY + CH - 1], 16, fill=0)
    solid = Image.new("RGBA", (W, H), CREAM); fg.paste(solid, (0, 0), hole)
    ImageDraw.Draw(fg).rounded_rectangle([CX, CY, CX + CW - 1, CY + CH - 1], 16, outline=LINE, width=2)
    fg.save(out_fg)


def wrap(d, text, font, width):
    words, lines, cur = text.split(), [], ""
    for w_ in words:
        t = (cur + " " + w_).strip()
        if d.textlength(t, font=font) <= width: cur = t
        else: lines.append(cur); cur = w_
    if cur: lines.append(cur)
    return lines


def card_title(out):
    im = Image.new("RGB", (W, H), CREAM); d = ImageDraw.Draw(im)
    photo = cover(Image.open(REPO / "src/SaigonBite.Web/wwwroot/img/scene/ctx-night-skyline-river.jpg").convert("RGB"), 640, 860)
    p = rounded(photo, 28); im.paste(p, (1160, 90), p)
    tl = Image.open(REPO / "design/brand/tdtu-logo.png").convert("RGBA"); tl = tl.resize((int(tl.width * 64 / tl.height), 64), Image.LANCZOS)
    im.paste(tl, (130, 88), tl)
    d.text((130 + tl.width + 22, 104), "TRƯỜNG ĐẠI HỌC TÔN ĐỨC THẮNG", font=F("Bold", 24), fill=INK, anchor="lm")
    d.text((130 + tl.width + 22, 138), "Khoa Công nghệ thông tin · Nhập môn Kỹ thuật phần mềm · Sem01_2627", font=F("Regular", 20), fill=MUTED, anchor="lm")
    lg = Image.open(REPO / "design/brand/logo-horizontal.png").convert("RGBA"); lg = lg.resize((820, int(lg.height * 820 / lg.width)), Image.LANCZOS)
    im.paste(lg, (118, 230), lg)
    d.text((130, 520), "Video demo cuối kỳ", font=F("ExtraBold", 60), fill=INK)
    d.text((130, 600), "Cloud-Kitchen Food Delivery Hub · Tier 4 · Bản phát hành v1.1.0", font=F("Medium", 27), fill=BRAND)
    y = 700
    for name, role in [("Lê Xuân Khánh · 524H0055", "UC1 Đặt và quản lý đơn hàng · R1 · Tier 4 (a) VNPay"),
                       ("Ngô Bình Minh · 524H0169", "UC2 Quản lý bếp và sức chứa · R2 · Tier 4 (b) Dashboard")]:
        d.rounded_rectangle([130, y, 1100, y + 84], 16, fill="#FFFFFF", outline=LINE, width=2)
        d.text((158, y + 26), name, font=F("Bold", 25), fill=INK, anchor="lm")
        d.text((158, y + 60), role, font=F("Regular", 20), fill=MUTED, anchor="lm")
        y += 100
    d.text((130, 912), "Giảng viên hướng dẫn: Phạm Thái Kỳ Trung  ·  Nhóm G7", font=F("Medium", 22), fill=INK)
    im.save(out)


def card_scope(out):
    im = Image.new("RGB", (W, H), CREAM); d = ImageDraw.Draw(im)
    d.text((130, 110), "Bài toán và phạm vi", font=F("ExtraBold", 54), fill=INK)
    d.text((130, 186), "SaigonBite – mạng lưới bếp chỉ giao hàng tại TP.HCM", font=F("Medium", 26), fill=MUTED)
    cols = [
        ("01", "Bài toán", ["Hai loại khách: nội địa và du lịch", "Giá theo tải bếp, giờ cao điểm, mưa", "Bếp đầy từ 90% thì ngưng nhận đơn", "Vòng đời đơn 8 trạng thái"], "ctx-kitchen-line.jpg"),
        ("02", "Tier 4", ["ASP.NET Core MVC · EF Core · SQL Server", "(a) Cổng thanh toán VNPay Sandbox", "(b) Bảng điều khiển quản trị", "(c) Kiểm thử đầu cuối Playwright"], "ctx-night-ben-thanh-warm.jpg"),
        ("03", "Hai use case CRUD", ["UC1 Đặt và quản lý đơn hàng", "Lê Xuân Khánh · 524H0055", "UC2 Quản lý bếp và sức chứa", "Ngô Bình Minh · 524H0169"], "ctx-chef-kitchen.jpg"),
    ]
    x = 130
    for num, head, items, photo in cols:
        d.rounded_rectangle([x, 270, x + 530, 950], 22, fill="#FFFFFF", outline=LINE, width=2)
        ph = rounded(cover(Image.open(REPO / f"src/SaigonBite.Web/wwwroot/img/scene/{photo}").convert("RGB"), 530, 230), 22)
        im.paste(ph, (x, 270), ph); d.rectangle([x, 470, x + 530, 500], fill="#FFFFFF")
        d.text((x + 34, 530), num, font=F("ExtraBold", 26), fill=BRAND)
        d.text((x + 34, 568), head, font=F("Bold", 34), fill=INK)
        yy = 640
        for it in items:
            d.ellipse([x + 36, yy + 11, x + 46, yy + 21], fill=BRAND)
            d.text((x + 62, yy), it, font=F("Regular", 23), fill=INK); yy += 64
        x += 565
    im.save(out)


def card_chapter(out, label, title, owner, photo):
    im = Image.new("RGB", (W, H), NAVY)
    ph = cover(Image.open(REPO / f"src/SaigonBite.Web/wwwroot/img/scene/{photo}").convert("RGB"), 820, H)
    grad = Image.new("L", (820, H)); grad.putdata([max(0, 255 - int(255 * (x / 560) ** 0.8)) if x < 560 else 0 for y in range(H) for x in range(820)])
    im.paste(ph, (W - 820, 0)); dark = Image.new("RGB", (820, H), NAVY); im.paste(dark, (W - 820, 0), grad)
    d = ImageDraw.Draw(im)
    d.text((150, 380), label.upper(), font=F("Bold", 30), fill="#F08A5D")
    for i, line in enumerate(wrap(d, title, F("ExtraBold", 72), 950)):
        d.text((150, 430 + i * 92), line, font=F("ExtraBold", 72), fill="#FFFFFF")
    d.text((150, 560 + 92 * (len(wrap(d, title, F("ExtraBold", 72), 950)) - 1)), owner, font=F("Medium", 32), fill="#C9D2DC")
    im.save(out)


def card_end(out, qr_url):
    import qrcode
    im = Image.new("RGB", (W, H), CREAM); d = ImageDraw.Draw(im)
    m = mark(110); im.paste(m, (130, 150), m)
    d.text((130, 300), "Cảm ơn thầy đã xem", font=F("ExtraBold", 66), fill=INK)
    d.text((130, 395), "Nhóm G7 · SaigonBite · bản phát hành v1.1.0", font=F("Medium", 28), fill=MUTED)
    rows = [("Dùng thử trên Azure", "saigonbite-g7.azurewebsites.net/demo"),
            ("Mã nguồn và bản phát hành", "github.com/bminhnemhoi/saigonbite-g7"),
            ("Thành viên", "Lê Xuân Khánh 524H0055 · Ngô Bình Minh 524H0169")]
    y = 500
    for k, v in rows:
        d.text((130, y), k, font=F("Medium", 22), fill=BRAND); d.text((130, y + 34), v, font=F("Bold", 32), fill=INK); y += 120
    q = qrcode.QRCode(border=2, box_size=14); q.add_data(qr_url); q.make(fit=True)
    qi = q.make_image(fill_color=NAVY, back_color="white").convert("RGB").resize((470, 470), Image.NEAREST)
    d.rounded_rectangle([1260, 250, 1790, 830], 26, fill="#FFFFFF", outline=LINE, width=2)
    im.paste(qi, (1290, 280)); d.text((1525, 790), "Quét để mở trang dùng thử", font=F("Medium", 22), fill=MUTED, anchor="mm")
    im.save(out)


def code_panel(lines, w, title, hl_lines=(), size=24):
    """a dark editor-like panel with line numbers"""
    f = ImageFont.truetype("C:/Windows/Fonts/consola.ttf", size); lh = int(size * 1.55)
    h = 70 + lh * len(lines) + 30
    im = Image.new("RGB", (w, h), "#1B2430"); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, w, 50], fill="#121A24")
    for i, c in enumerate(("#FF5F57", "#FEBC2E", "#28C840")): d.ellipse([20 + i * 26, 18, 34 + i * 26, 32], fill=c)
    d.text((110, 25), title, font=F("Medium", 19), fill="#AAB4C0", anchor="lm")
    for i, (no, txt) in enumerate(lines):
        y = 70 + i * lh
        if no in hl_lines: d.rectangle([0, y - 6, w, y + lh - 8], fill="#3A2A1E")
        if no is not None: d.text((22, y), f"{no:>3}", font=f, fill="#5C6B7A")
        col = "#E6EDF3"
        s = txt
        if s.strip().startswith("//"): col = "#7FA37A"
        d.text((90 if no is not None else 22, y), s, font=f, fill=col)
    return rounded(im, 16)
