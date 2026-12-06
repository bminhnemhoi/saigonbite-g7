"""Compose the final video: per-scene clips (framed app recordings, animated stills, cards), crossfades, subtitles, loudness."""
import json, math, os, pathlib, re, subprocess, sys
from PIL import Image, ImageDraw
import gfx
from scenes import SCENES

ROOT = pathlib.Path("..").resolve()
A, C, CL = ROOT / "audio", ROOT / "cards", ROOT / "clips"
CL.mkdir(exist_ok=True)
D = json.load(open(A / "durations.json"))
FPS, GAP, LEAD, TAIL, XF = 30, 0.5, 0.6, 0.5, 0.3
REPO = gfx.REPO
ASSETS = pathlib.Path(os.environ.get("SB_VIDEO_ASSETS", "assets"))   # vnpay_0.png, vnpay_1.png, ...
EV = REPO / "docs/part3/evidence"
ONLY = [a for a in sys.argv[1:] if not a.startswith("--")]


def run(cmd, **kw):
    r = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace", **kw)
    if r.returncode:
        print(r.stderr[-3000:]); raise SystemExit("ffmpeg failed")
    return r


def fr(t):
    return round(t * FPS) / FPS


# ------------------------------------------------------------------ timing
def static_timing(sid):
    starts, t = [], LEAD
    for d in D[sid]:
        starts.append(t); t += d + GAP
    return starts, fr(t - GAP + TAIL)


def app_timing(sid, rec):
    marks = [m for m in rec["marks"] if m.get("scene") == sid]
    t0 = next(m["t"] for m in marks if m["ev"] == "start")
    t1 = next(m["t"] for m in marks if m["ev"] == "end")
    starts = [m["t"] - t0 for m in marks if m["ev"] == "beat"]
    return starts, fr(t1 - t0), t0


# ------------------------------------------------------------------ audio
def audio_args(sid, starts, dur):
    ins, flt = [], []
    for i, s in enumerate(starts):
        ins += ["-i", str(A / f"{sid}_{i}.mp3")]
    return ins, starts


def audio_filter(first_idx, starts, dur):
    parts, labels = [], []
    for i, s in enumerate(starts):
        ms = int(s * 1000)
        parts.append(f"[{first_idx + i}:a]aresample=48000,aformat=channel_layouts=stereo,adelay={ms}|{ms}[a{i}]")
        labels.append(f"[a{i}]")
    parts.append(f"{''.join(labels)}amix=inputs={len(labels)}:normalize=0:dropout_transition=0,apad,atrim=0:{dur:.3f}[aout]")
    return ";".join(parts)


ENC = ["-c:v", "libx264", "-preset", "medium", "-crf", "16", "-pix_fmt", "yuv420p", "-r", str(FPS),
       "-c:a", "aac", "-b:a", "192k", "-ar", "48000", "-ac", "2", "-movflags", "+faststart"]


def frame_assets(sc):
    bg, fg = C / f"bg_{sc['id']}.png", C / f"fg_{sc['id']}.png"
    gfx.template(sc["title"], sc.get("owner", ""), bg, fg)
    return bg, fg


def compose_framed(sc, content_args, starts, dur, out):
    """content_args: ffmpeg input args for the content stream (index 1)"""
    bg, fg = frame_assets(sc)
    ins = ["-loop", "1", "-framerate", str(FPS), "-t", f"{dur:.3f}", "-i", str(bg)] + content_args + \
          ["-loop", "1", "-framerate", str(FPS), "-t", f"{dur:.3f}", "-i", str(fg)]
    a_ins, _ = audio_args(sc["id"], starts, dur)
    vf = (f"[1:v]fps={FPS},scale=1664:936:flags=lanczos,setsar=1,tpad=stop_mode=clone:stop_duration=5,trim=0:{dur:.3f},setpts=PTS-STARTPTS[c];"
          f"[0:v][c]overlay=128:64:shortest=1[b];[b][2:v]overlay=0:0:shortest=1,format=yuv420p,setsar=1[vout]")
    flt = vf + ";" + audio_filter(3, starts, dur)
    run(["ffmpeg", "-y", "-loglevel", "error"] + ins + a_ins + ["-filter_complex", flt, "-map", "[vout]", "-map", "[aout]", "-t", f"{dur:.3f}"] + ENC + [str(out)])


# ------------------------------------------------------------------ app scenes
REC = json.load(open(ROOT / "rec/app/frames.json")) if (ROOT / "rec/app/frames.json").exists() else None
AZ = json.load(open(ROOT / "rec/azure/frames.json")) if (ROOT / "rec/azure/frames.json").exists() else None


def time_map(sid, starts, dur):
    """fast-forward the stretches where the browser is still busy after the narration has ended"""
    segs = []   # (a, b, factor) in source seconds
    nar = D[sid]
    for i in range(len(starts)):
        end_n = starts[i] + nar[i]
        nxt = starts[i + 1] if i + 1 < len(starts) else dur
        g = nxt - end_n
        if g > 1.6:
            a, b = end_n + 0.25, nxt - 0.25
            target = max(0.7, g / 3.2) - 0.5
            segs.append((a, b, max(1.0, (b - a) / max(target, 0.2))))

    def m(t):
        out = t
        for a, b, f in segs:
            if t <= a: break
            out -= (min(t, b) - a) * (1 - 1 / f)
        return out
    return m, segs


def app_clip(sc, rec, recdir, out):
    starts, dur, t0 = app_timing(sc["id"], rec)
    m, segs = time_map(sc["id"], starts, dur)
    frames = sorted(rec["frames"])
    t1 = t0 + dur
    before = [f for f in frames if f[0] <= t0]
    inside = [f for f in frames if t0 < f[0] < t1]
    seq = ([before[-1]] if before else []) + inside
    lst = []
    for i, (ts_, name) in enumerate(seq):
        start = max(ts_, t0) - t0; end = (seq[i + 1][0] if i + 1 < len(seq) else t1) - t0
        d = m(end) - m(start)
        lst.append(f"file '{(recdir / name).as_posix()}'" + chr(10) + f"duration {max(d, 0.0005):.5f}")
    lst.append(f"file '{(recdir / seq[-1][1]).as_posix()}'")
    lf = CL / f"{sc['id']}_frames.txt"; lf.write_text(chr(10).join(lst), encoding="utf-8")
    starts2, dur2 = [m(s) for s in starts], fr(m(dur))
    if segs: print(f"  {sc['id']}: fast-forward {len(segs)} stretch(es), {dur:.1f}s -> {dur2:.1f}s")
    compose_framed(sc, ["-f", "concat", "-safe", "0", "-i", str(lf)], starts2, dur2, out)
    return starts2, dur2


# ------------------------------------------------------------------ stills
CWID, CHEI = 1664, 936


def canvas_for(path, bg="#FFFFFF", margin=0.04, scale_to=3328):
    im = Image.open(path).convert("RGB")
    W = scale_to; H = round(W * CHEI / CWID)
    k = min(W * (1 - 2 * margin) / im.width, H * (1 - 2 * margin) / im.height)
    nw, nh = round(im.width * k), round(im.height * k)
    cv = Image.new("RGB", (W, H), bg); ox, oy = (W - nw) // 2, (H - nh) // 2
    cv.paste(im.resize((nw, nh), Image.LANCZOS), (ox, oy))
    return cv, (lambda x, y: (ox + x * k, oy + y * k))


def ease(t):
    return t * t * (3 - 2 * t)


def render_shot(pipe, cv, to_cv, n, z0, z1, c0, c1, boxes):
    """z: zoom (1 = whole canvas); c: centre in source-image coords; boxes: [(x0,y0,x1,y1, t_on)] in image coords"""
    W, H = cv.size
    for f in range(n):
        k = ease(min(1, f / max(1, n - 1)))
        z = z0 + (z1 - z0) * k
        cx, cy = to_cv(c0[0] + (c1[0] - c0[0]) * k, c0[1] + (c1[1] - c0[1]) * k)
        w, h = W / z, H / z
        x0 = min(max(cx - w / 2, 0), W - w); y0 = min(max(cy - h / 2, 0), H - h)
        im = cv.resize((CWID, CHEI), Image.BICUBIC, box=(x0, y0, x0 + w, y0 + h))
        t = f / FPS
        if boxes:
            ov = Image.new("RGBA", im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(ov)
            for bx in boxes:
                if t < bx[4]: continue
                a = min(1, (t - bx[4]) / 0.35)
                p0 = to_cv(bx[0], bx[1]); p1 = to_cv(bx[2], bx[3])
                s = CWID / w
                r = [(p0[0] - x0) * s - 8, (p0[1] - y0) * s - 8, (p1[0] - x0) * s + 8, (p1[1] - y0) * s + 8]
                d.rounded_rectangle(r, 12, outline=(184, 60, 15, int(255 * a)), width=5)
                d.rounded_rectangle([r[0] - 6, r[1] - 6, r[2] + 6, r[3] + 6], 16, outline=(184, 60, 15, int(60 * a)), width=6)
            im = Image.alpha_composite(im.convert("RGBA"), ov).convert("RGB")
        pipe.stdin.write(im.tobytes())


def still_clip(sc, shots, out):
    """shots: one entry per beat: (canvas_key, z0, z1, c0, c1, boxes)"""
    starts, dur = static_timing(sc["id"])
    cont = CL / f"{sc['id']}_content.mp4"
    p = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{CWID}x{CHEI}",
                          "-r", str(FPS), "-i", "-", "-c:v", "libx264", "-preset", "fast", "-crf", "14", "-pix_fmt", "yuv420p", str(cont)],
                         stdin=subprocess.PIPE)
    total = round(dur * FPS); done = 0
    for i, (key, z0, z1, c0, c1, boxes) in enumerate(shots):
        cv, to_cv = CANV[key]()
        boxes = [tuple(CODE_BOX) + (b[1],) if b[0] == "CODE" else b for b in boxes]
        end = starts[i + 1] if i + 1 < len(starts) else dur
        n = round(end * FPS) - done if i else round(end * FPS)
        render_shot(p, cv, to_cv, n, z0, z1, c0, c1, [(b[0], b[1], b[2], b[3], b[4] + (LEAD if i == 0 else 0)) for b in boxes])
        done += n
    p.stdin.close(); p.wait()
    compose_framed(sc, ["-i", str(cont)], starts, dur, out)
    return starts, dur


def code_slide():
    z = (REPO / "src/SaigonBite.Business/Payments/ZaloPayStrategy.cs").read_text(encoding="utf-8").splitlines()
    reg = (REPO / "src/SaigonBite.Web/Infrastructure/OrderingRegistration.cs").read_text(encoding="utf-8").splitlines()
    top = gfx.code_panel([(i + 1, l[:150]) for i, l in enumerate(z)], 3200, "src/SaigonBite.Business/Payments/ZaloPayStrategy.cs  ·  lớp mới (17 dòng)", size=36)
    bot = gfx.code_panel([(i + 1, l) for i, l in enumerate(reg) if 20 <= i <= 26], 3200,
                         "src/SaigonBite.Web/Infrastructure/OrderingRegistration.cs  ·  thêm 1 dòng", hl_lines=(26,), size=36)
    cv = Image.new("RGB", (3328, 1872), "#F6F1E7"); d = ImageDraw.Draw(cv)
    d.text((64, 70), "Change Request tuần 5: thêm ví ZaloPay cho khách nội địa", font=gfx.F("Bold", 58), fill=gfx.INK, anchor="lm")
    cv.paste(top, (64, 140), top); y2 = 140 + top.height + 40; cv.paste(bot, (64, y2), bot)
    CODE_BOX[:] = [64, y2 + 70 + 5 * 55 - 10, 64 + 3200, y2 + 70 + 6 * 55 - 10]
    return cv, (lambda x, y: (x, y))


CODE_BOX = [0, 0, 0, 0]


def stat_slide():
    out = subprocess.run(["git", "-C", str(REPO), "show", "--stat=90", "--format=commit %h%n%n    %s", "ab3b4e3"], capture_output=True, text=True, encoding="utf-8").stdout.rstrip().splitlines()
    panel = gfx.code_panel([(None, "$ git show --stat ab3b4e3")] + [(None, l) for l in out], 2900, "PowerShell · saigonbite-g7", size=34)
    cv = Image.new("RGB", (3328, 1872), "#F6F1E7"); cv.paste(panel, ((3328 - panel.width) // 2, (1872 - panel.height) // 2), panel)
    oy = (1872 - panel.height) // 2; ox = (3328 - panel.width) // 2
    return cv, (lambda x, y: (ox + x, oy + y))  # panel coordinates


CANV = {
    "uc": lambda: canvas_for(REPO / "design/uml/out/usecase_overview.png"),
    "state": lambda: canvas_for(REPO / "design/uml/out/state_order.png"),
    "strategy": lambda: canvas_for(REPO / "design/uml/out/class_strategy.png"),
    "comp": lambda: canvas_for(REPO / "design/part3/p3_components.png"),
    "vn0": lambda: canvas_for(ASSETS / "vnpay_0.png", bg="#F6F1E7", margin=0.02),
    "vn1": lambda: canvas_for(ASSETS / "vnpay_1.png", bg="#F6F1E7", margin=0.02),
    "code": code_slide, "stat": stat_slide,
    "unit": lambda: canvas_for(EV / "evidence-unit-console.png", bg="#0C0C0C", margin=0.01),
    "e2e": lambda: canvas_for(EV / "evidence-e2e-console.png", bg="#0C0C0C", margin=0.01),
    "ci": lambda: canvas_for(ROOT / "shots/ci.png", margin=0.01),
}

STILLS = {
    "s03": [("uc", 1.0, 1.12, (1825, 1300), (1825, 1300), []),
            ("state", 1.0, 1.35, (877, 900), (877, 1500), []),
            ("strategy", 1.0, 1.15, (1330, 913), (1330, 913), []),
            ("comp", 1.0, 1.1, (1118, 725), (1118, 725), [])],
    "s11": [("vn0", 1.0, 1.08, (720, 478), (720, 478), [(120, 92, 345, 145, 3.0), (1215, 578, 1362, 622, 6.5)]),
            ("vn0", 1.08, 1.9, (720, 478), (960, 700), [(752, 712, 1178, 766, 1.8)]),
            ("vn1", 1.0, 1.25, (720, 478), (880, 560), [(285, 98, 345, 122, 1.0), (752, 712, 1178, 766, 3.0)])],
    "s12": [("code", 1.0, 1.03, (1664, 936), (1664, 1000), [("CODE", 4.0)]),
            ("stat", 1.0, 1.05, (1664, 936), (1664, 936), [(8, 340, 1960, 728, 2.0)])],
    "s13": [("unit", 1.0, 1.45, (1320, 907), (950, 1250), [(10, 1552, 560, 1628, 4.5)]),
            ("e2e", 1.0, 1.1, (1320, 667), (1100, 700), [(20, 540, 1880, 925, 1.0), (10, 1090, 420, 1150, 4.5)]),
            ("ci", 1.0, 1.15, (1080, 675), (1300, 560), [(565, 440, 1340, 520, 1.0), (572, 750, 962, 817, 2.5)])],
}


# ------------------------------------------------------------------ cards
def card_clip(sc, out):
    starts, dur = static_timing(sc["id"])
    img = C / f"card_{sc['id']}.png"
    kind = sc["card"]
    if kind == "title": gfx.card_title(img)
    elif kind == "scope": gfx.card_scope(img)
    elif kind == "end": gfx.card_end(img, "https://saigonbite-g7.azurewebsites.net/demo")
    else:
        photo = {"c1": "ctx-night-market.jpg", "c2": "ctx-kitchen-line.jpg", "c3": "ctx-night-ben-thanh.jpg"}[sc["id"]]
        gfx.card_chapter(img, *sc["chapter"], photo)
    a_ins, _ = audio_args(sc["id"], starts, dur)
    vf = f"[0:v]scale=3840:2160,zoompan=z='1+0.03*on/{round(dur * FPS)}':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d={round(dur * FPS)}:s=1920x1080:fps={FPS},format=yuv420p,setsar=1[vout]"
    run(["ffmpeg", "-y", "-loglevel", "error", "-loop", "1", "-framerate", str(FPS), "-t", f"{dur:.3f}", "-i", str(img)] + a_ins +
        ["-filter_complex", vf + ";" + audio_filter(1, starts, dur), "-map", "[vout]", "-map", "[aout]", "-t", f"{dur:.3f}"] + ENC + [str(out)])
    return starts, dur


# ------------------------------------------------------------------ subtitles
def chunks(text, limit=86):
    parts = re.split(r"(?<=[.:;!?])\s+", text)
    out = []
    for p in parts:
        while len(p) > limit:
            cut = max(p.rfind(", ", 0, limit), p.rfind(" ", 0, limit) if p.rfind(", ", 0, limit) < limit * 0.45 else -1)
            cut = cut if cut > 0 else limit
            out.append(p[:cut + 1].strip()); p = p[cut + 1:].strip()
        if p: out.append(p)
    return out


def ts(t, srt=False):
    h = int(t // 3600); m = int(t % 3600 // 60); s = t % 60
    return f"{h:02d}:{m:02d}:{s:06.3f}".replace(".", ",") if srt else f"{h}:{m:02d}:{s:05.2f}"


def main():
    meta = {}
    mp = CL / "meta.json"
    if mp.exists(): meta = json.load(open(mp))
    for sc in SCENES:
        sid = sc["id"]
        if ONLY and sid not in ONLY: continue
        out = CL / f"{sid}.mp4"; print("clip", sid, flush=True)
        if sc["kind"] == "card": starts, dur = card_clip(sc, out)
        elif sid == "s14": starts, dur = app_clip(sc, AZ, ROOT / "rec/azure", out)
        elif sc["kind"] == "app": starts, dur = app_clip(sc, REC, ROOT / "rec/app", out)
        else: starts, dur = still_clip(sc, STILLS[sid], out)
        meta[sid] = {"starts": starts, "dur": dur}
        json.dump(meta, open(mp, "w"), indent=1)


def final():
    meta = json.load(open(CL / "meta.json"))
    ids = [s["id"] for s in SCENES]
    durs = [run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(CL / f"{i}.mp4")]).stdout.strip() for i in ids]
    durs = [float(x) for x in durs]
    offs, acc = [], 0.0
    for k, d in enumerate(durs):
        offs.append(acc - XF * k if k else 0.0); acc += d
    # subtitles (ASS + SRT) on the final timeline
    ass = ["[Script Info]", "ScriptType: v4.00+", "PlayResX: 1920", "PlayResY: 1080", "WrapStyle: 0", "",
           "[V4+ Styles]",
           "Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding",
           "Style: Ink,Be Vietnam Pro Medium,31,&H0033291F,&H0033291F,&H00E7F1F6,&H00000000,0,0,0,0,100,100,0,0,1,0,0,2,140,140,22,1",
           "Style: Light,Be Vietnam Pro Medium,31,&H00FFFFFF,&H00FFFFFF,&H002E2013,&H802E2013,0,0,0,0,100,100,0,0,1,0,0,2,140,140,36,1",
           "", "[Events]", "Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text"]
    srt, n, chapters = [], 0, []
    for k, sc in enumerate(SCENES):
        sid = sc["id"]; base = offs[k]
        chapters.append((base, sc.get("title") or {"title": "Mở đầu", "scope": "Bài toán và phạm vi", "end": "Kết thúc"}.get(sc.get("card"), sc.get("chapter", ("", ""))[1])))
        style = "Light" if sc.get("card") == "chapter" else "Ink"
        for i, text in enumerate(sc["beats"]):
            b0 = base + meta[sid]["starts"][i]; d = D[sid][i]
            cs = chunks(text); tot = sum(len(c) for c in cs); t = b0
            for c in cs:
                e = t + d * len(c) / tot
                ass.append(f"Dialogue: 0,{ts(t)},{ts(e - 0.04)},{style},,0,0,0,,{c}")
                n += 1; srt.append(f"{n}\n{ts(t, True)} --> {ts(e - 0.04, True)}\n{c}\n")
                t = e
    (ROOT / "subs.ass").write_text("\n".join(ass) + "\n", encoding="utf-8-sig")
    (ROOT / "TeamG7_Final_Demo.srt").write_text("\n".join(srt), encoding="utf-8")
    (ROOT / "chapters.txt").write_text("\n".join(f"{int(t // 60):02d}:{int(t % 60):02d}  {name}" for t, name in chapters) + "\n", encoding="utf-8")
    ins = []
    for i in ids: ins += ["-i", str(CL / f"{i}.mp4")]
    f, vprev, aprev = [], "0:v", "0:a"
    for k in range(1, len(ids)):
        f.append(f"[{vprev}][{k}:v]xfade=transition=fade:duration={XF}:offset={offs[k]:.3f}[v{k}]")
        f.append(f"[{aprev}][{k}:a]acrossfade=d={XF}:c1=tri:c2=tri[a{k}]")
        vprev, aprev = f"v{k}", f"a{k}"
    fontsdir = str(gfx.FD).replace("\\", "/").replace(":", "\\:")
    subs = str(ROOT / "subs.ass").replace("\\", "/").replace(":", "\\:")
    f.append(f"[{vprev}]ass='{subs}':fontsdir='{fontsdir}',format=yuv420p[vf]")
    f.append(f"[{aprev}]loudnorm=I=-16:TP=-1.5:LRA=11,aresample=48000[af]")
    out = ROOT / "TeamG7_Final_Demo.mp4"
    run(["ffmpeg", "-y", "-loglevel", "error"] + ins + ["-filter_complex", ";".join(f), "-map", "[vf]", "-map", "[af]",
         "-c:v", "libx264", "-preset", "slow", "-crf", "20", "-pix_fmt", "yuv420p", "-r", str(FPS), "-c:a", "aac", "-b:a", "192k",
         "-ar", "48000", "-movflags", "+faststart",
         "-metadata", "title=SaigonBite – Team G7 – Final demo (v1.1.0)", "-metadata", "comment=Narration: synthetic voice (Microsoft Edge TTS, vi-VN-NamMinhNeural)",
         str(out)])
    print("final", out, round(acc - XF * (len(ids) - 1), 1), "s")


if __name__ == "__main__":
    if "--final" in sys.argv: final()
    else: main()
