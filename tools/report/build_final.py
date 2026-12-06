"""Build the consolidated Final report (Parts 1, 2 and 3, Lessons Learnt, Appendix A–C) as .docx.

Based on build_part3.py: Parts 1 and 2 are kept from the Part 2 report, Part 3 is rebuilt from the test evidence, and an
English TDTU cover page is put in front.

The cover, the intellectual-property page and the table of contents come from the team's Part 2 report; the tables are the
Part 3 tables of the SE report template (indices 12-21). Test verdicts are read from the TRX files of the test runs and from
manual-results.json, never typed by hand.

Usage:
  python build_part3.py <repo_root> <part2_docx> <template_docx> <out_docx>
         --evidence DIR   (unit.trx, evidence-*.png, manual/manual-results.json)
         --e2e DIR        (e2e.trx, screens/)
         --shots DIR      (p3-*.png screenshots of the running app)
         [--deploy URL] [--video TEXT] [--paypal simulated|sandbox] [--git-shot PNG] [--ci-run URL]
"""
import argparse
import copy
import json
import pathlib
import re
import subprocess
import sys
import xml.etree.ElementTree as ET

import docx
from docx.enum.section import WD_ORIENT, WD_SECTION
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.opc.constants import RELATIONSHIP_TYPE as RT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor
from docx.table import Table
from docx.text.paragraph import Paragraph
from PIL import Image

sys.path.insert(0, str(pathlib.Path(__file__).parent))
import content_part3 as C  # noqa: E402
import content_final as F  # noqa: E402
import testplan_part3 as TP  # noqa: E402

ap = argparse.ArgumentParser()
ap.add_argument("root"); ap.add_argument("part2"); ap.add_argument("template"); ap.add_argument("out")
ap.add_argument("--evidence", required=True); ap.add_argument("--e2e", required=True); ap.add_argument("--shots", required=True)
ap.add_argument("--deploy", default="")
ap.add_argument("--video", default="SaigonBite_Part3_Demo.mp4 – in the submission folder and on the team Google Drive")
ap.add_argument("--paypal", choices=["simulated", "sandbox"], default="simulated")
ap.add_argument("--git-shot", default="")
ap.add_argument("--ci-run", default="")
ap.add_argument("--vnpay", nargs=2, default=None, help="two screenshots: paid, then cancelled")
ap.add_argument("--demo-shot", default="")
ap.add_argument("--logo", required=True)
a = ap.parse_args()

ROOT = pathlib.Path(a.root)
EV, E2E, SHOTS = pathlib.Path(a.evidence), pathlib.Path(a.e2e), pathlib.Path(a.shots)
DIAG = ROOT / "design/part3"
SLATE = RGBColor(0x5B, 0x6B, 0x7A)
INK = RGBColor(0x1F, 0x29, 0x33)
DEPLOY = a.deploy or "[deployed link – see readme.txt]"

doc = docx.Document(a.part2)
tpl = docx.Document(a.template)
body = doc.element.body


# ------------------------------------------------------------------ test results
def ids_in(text):
    """'T-07..T-13', 'S-01…S-15', 'SM-01' -> list of single IDs."""
    out = []
    for m in re.finditer(r"\b(T|S|PR|SM|PS|OS|H|AC|CR|R1|VP|E2E|M)-(\d{2})(?:\s*(?:\.\.|…)\s*(?:\1-)?(\d{2}))?", text):
        p, lo, hi = m.group(1), int(m.group(2)), m.group(3)
        out += [f"{p}-{n:02d}" for n in (range(lo, int(hi) + 1) if hi else [lo])]
    return out


def read_trx(path):
    ns = "{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}"
    root = ET.parse(path).getroot()
    classes = {u.get("id"): u.find(f"{ns}TestMethod").get("className").split(".")[-1] for u in root.iter(f"{ns}UnitTest")}
    return [(r.get("testName"), r.get("outcome"), classes.get(r.get("testId"), "")) for r in root.iter(f"{ns}UnitTestResult")]


UNIT = read_trx(EV / "unit.trx")
E2ERES = read_trx(E2E / "e2e.trx")
MANUAL = json.loads((EV / "manual" / "manual-results.json").read_text(encoding="utf-8"))
OUTCOMES = {}
for name, outcome, _ in UNIT + E2ERES:
    for i in set(ids_in(name) + [v for k, v in C.TEST_ALIASES.items() if k in name]):
        OUTCOMES.setdefault(i, []).append(outcome)
for mid, r in MANUAL.items():
    OUTCOMES.setdefault(mid, []).append("Passed" if r["pass"] else "Failed")


def verdict(id_text):
    ids = ids_in(id_text)
    if not ids or any(i not in OUTCOMES for i in ids):
        return "Not run"
    return "Pass" if all(o == "Passed" for i in ids for o in OUTCOMES[i]) else "Fail"


N_UNIT, N_E2E = len(UNIT), len(E2ERES)
N_UNIT_PASS = sum(o == "Passed" for _, o, _ in UNIT)
N_E2E_PASS = sum(o == "Passed" for _, o, _ in E2ERES)


def fill_counts(v):
    """The texts say {UNIT} and {E2E}; the numbers come from the TRX files of this run, never typed by hand."""
    if isinstance(v, str):
        return v.replace("{UNIT}", str(N_UNIT)).replace("{E2E}", str(N_E2E))
    if isinstance(v, (list, tuple)):
        return type(v)(fill_counts(x) for x in v)
    return v


for _mod in (C, F):
    for _name in [n for n in dir(_mod) if n.isupper()]:
        setattr(_mod, _name, fill_counts(getattr(_mod, _name)))


# ------------------------------------------------------------------ git facts
def git(*args):
    r = subprocess.run(["git", "-C", str(ROOT), *args], capture_output=True, text=True, encoding="utf-8")
    return r.stdout.strip()


REF = "origin/main" if git("rev-parse", "--verify", "-q", "origin/main") else "main"
AUTHORS = git("log", REF, "--format=%an").splitlines()
M_COMMITS = sum(1 for x in AUTHORS if x.lower() in ("bminhnemhoi", "ngô bình minh", "ngo binh minh"))
K_COMMITS = sum(1 for x in AUTHORS if "khanh" in x.lower() or "khánh" in x.lower())
for _who, _n in (("524H0055", K_COMMITS), ("524H0169", M_COMMITS)):
    if _n <= 10:
        print(f"WARNING: {_who} has {_n} commits on {REF}; the specification asks for more than 10 per student", file=sys.stderr)
CR_SHA = git("log", REF, "--format=%h", "--grep=^Change Request: add ZaloPay", "-n", "1")
CR_STAT = git("show", CR_SHA, "--stat=72", "--format=commit %h%nAuthor: %an%nDate:   %ad%n%n    %s", "--date=format:%d %b %Y %H:%M") if CR_SHA else ""


# ------------------------------------------------------------------ helpers (same conventions as build_report.py)
def find_para(start, style=None):
    for p in doc.paragraphs:
        if p.text.strip().startswith(start) and (style is None or p.style.name == style):
            return p
    raise KeyError(start)


def set_para_text(p, text):
    runs = p.runs
    runs[0].text = text
    for r in runs[1:]:
        r._r.getparent().remove(r._r)


def data_rpr():
    r = doc.tables[6].rows[1].cells[1].paragraphs[0].runs[0]._r
    return copy.deepcopy(r.rPr) if r.rPr is not None else None


DATA_RPR = data_rpr()


def write_cell(cell, text, bold=False, size=None):
    paras = text if isinstance(text, list) else str(text).split("\n")
    ppr = cell.paragraphs[0]._p.pPr
    ppr = copy.deepcopy(ppr) if ppr is not None else None
    for p in list(cell.paragraphs):
        p._p.getparent().remove(p._p)
    for t in paras:
        p = cell.add_paragraph()
        if ppr is not None:
            p._p.insert(0, copy.deepcopy(ppr))
        r = p.add_run(t)
        if DATA_RPR is not None:
            r._r.insert(0, copy.deepcopy(DATA_RPR))
        r.bold = True if bold else None
        r.italic = None
        r.font.color.rgb = INK
        if size:
            r.font.size = Pt(size)


def write_header(cell, text, size=None):
    p = cell.paragraphs[0]
    if p.runs:
        p.runs[0].text = text
        for r in p.runs[1:]:
            r._r.getparent().remove(r._r)
    else:
        p.add_run(text).bold = True
    if size:
        p.runs[0].font.size = Pt(size)
    for extra in cell.paragraphs[1:]:
        extra._p.getparent().remove(extra._p)


def end_insert(el):
    body.find(qn("w:sectPr")).addprevious(el)


def clone_rows(table, n):
    rows = table._tbl.findall(qn("w:tr"))
    first = rows[1]
    for r in rows[1:]:
        table._tbl.remove(r)
    for _ in range(n):
        table._tbl.append(copy.deepcopy(first))


def set_widths(t, widths):
    tbl = t._tbl
    for gc, w in zip(tbl.tblGrid.findall(qn("w:gridCol")), widths):
        gc.set(qn("w:w"), str(int(w * 1440)))
    for row in t.rows:
        for c, w in zip(row.cells, widths):
            c.width = Inches(w)
    tblw = tbl.tblPr.find(qn("w:tblW"))
    if tblw is None:
        tblw = OxmlElement("w:tblW"); tbl.tblPr.append(tblw)
    tblw.set(qn("w:w"), str(int(sum(widths) * 1440))); tblw.set(qn("w:type"), "dxa")


def repeat_header(t):
    trpr = t.rows[0]._tr.get_or_add_trPr()
    if trpr.find(qn("w:tblHeader")) is None:
        h = OxmlElement("w:tblHeader"); h.set(qn("w:val"), "true"); trpr.append(h)


def tpl_table(index, n_rows=None, headers=None, widths=None, header_size=None):
    tbl = copy.deepcopy(tpl.tables[index]._tbl)
    end_insert(tbl)
    t = Table(tbl, doc._body)
    if n_rows is not None:
        clone_rows(t, n_rows)
    if headers:
        for j, h in enumerate(headers):
            write_header(t.rows[0].cells[j], h, header_size)
    if widths:
        set_widths(t, widths)
    repeat_header(t)
    return t


def fill(t, rows, size=None, bold_first=True):
    for i, row in enumerate(rows):
        for j, v in enumerate(row):
            write_cell(t.rows[i + 1].cells[j], v, bold=(bold_first and j == 0), size=size)


def para(text="", bold_lead=None, size=None, italic=False, align=None, space_after=None, keep=False):
    p = doc.add_paragraph()
    if bold_lead:
        r = p.add_run(bold_lead); r.bold = True
        if size:
            r.font.size = Pt(size)
    if text:
        r = p.add_run(text); r.italic = italic or None
        if size:
            r.font.size = Pt(size)
    if align is not None:
        p.alignment = align
    if space_after is not None:
        p.paragraph_format.space_after = Pt(space_after)
    if keep:
        p.paragraph_format.keep_with_next = True
    return p


def link(p, url, text=None):
    if not url.startswith("http"):
        return p.add_run(text or url)
    r_id = p.part.relate_to(url, RT.HYPERLINK, is_external=True)
    h = OxmlElement("w:hyperlink"); h.set(qn("r:id"), r_id)
    r = OxmlElement("w:r"); rpr = OxmlElement("w:rPr")
    col = OxmlElement("w:color"); col.set(qn("w:val"), "0563C1"); rpr.append(col)
    u = OxmlElement("w:u"); u.set(qn("w:val"), "single"); rpr.append(u)
    r.append(rpr)
    t = OxmlElement("w:t"); t.text = text or url; t.set(qn("xml:space"), "preserve"); r.append(t)
    h.append(r); p._p.append(h)
    return h


def heading(text, level):
    return doc.add_paragraph(text, style=f"Heading {level}")


def section(landscape):
    s = doc.add_section(WD_SECTION.NEW_PAGE)
    if landscape:
        s.orientation, s.page_width, s.page_height = WD_ORIENT.LANDSCAPE, Inches(11), Inches(8.5)
        s.left_margin = s.right_margin = Inches(0.7)
        s.top_margin, s.bottom_margin = Inches(0.6), Inches(0.65)
    else:
        s.orientation, s.page_width, s.page_height = WD_ORIENT.PORTRAIT, Inches(8.5), Inches(11)
        s.left_margin = s.right_margin = Inches(1.0)
        s.top_margin, s.bottom_margin = Inches(0.8333), Inches(0.9028)
    return s


COUNT = {"fig": 0, "tab": 0}
PREFIX = ["3"]


def caption(kind, text):
    COUNT[kind] += 1
    label = f"{'Figure' if kind == 'fig' else 'Table'} {PREFIX[0]}.{COUNT[kind]}. "
    c = doc.add_paragraph(); c.alignment = WD_ALIGN_PARAGRAPH.CENTER if kind == "fig" else WD_ALIGN_PARAGRAPH.LEFT
    r = c.add_run(label); r.bold = True; r.font.size = Pt(9.5)
    r = c.add_run(text); r.italic = True; r.font.size = Pt(9.5); r.font.color.rgb = SLATE
    if kind == "fig":
        c.paragraph_format.space_after = Pt(10)
    else:
        c.paragraph_format.keep_with_next = True
        c.paragraph_format.space_before = Pt(6); c.paragraph_format.space_after = Pt(3)
    return c


def table_caption(text):
    return caption("tab", text)


def figure(path, text, max_w, max_h):
    path = pathlib.Path(path)
    if not path.exists():
        para(f"[missing figure: {path.name}]", italic=True)
        COUNT["fig"] += 1
        return
    im = Image.open(path)
    w = min(max_w, max_h * im.width / im.height)
    p = doc.add_paragraph(); p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.keep_with_next = True; p.paragraph_format.space_after = Pt(2)
    p.add_run().add_picture(str(path), width=Inches(w))
    caption("fig", text)


def figure_pair(p1, p2, text, each_w=3.05, max_h=4.0):
    t = doc.add_table(rows=1, cols=2)
    for cell, path in zip(t.rows[0].cells, (p1, p2)):
        im = Image.open(path)
        w = min(each_w, max_h * im.width / im.height)
        par = cell.paragraphs[0]; par.alignment = WD_ALIGN_PARAGRAPH.CENTER
        par.add_run().add_picture(str(path), width=Inches(w))
    caption("fig", text)


def shade(cell, fill_hex):
    tcpr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd"); shd.set(qn("w:val"), "clear"); shd.set(qn("w:color"), "auto"); shd.set(qn("w:fill"), fill_hex)
    tcpr.append(shd)


def borders(t, color="BFBFBF"):
    b = OxmlElement("w:tblBorders")
    for side in ("top", "left", "bottom", "right"):
        e = OxmlElement(f"w:{side}"); e.set(qn("w:val"), "single"); e.set(qn("w:sz"), "4"); e.set(qn("w:color"), color)
        b.append(e)
    t._tbl.tblPr.append(b)


def code_block(lines, size=7.5, width=6.5):
    t = doc.add_table(rows=1, cols=1)
    borders(t); set_widths(t, [width])
    cell = t.rows[0].cells[0]; shade(cell, "F5F5F5")
    p = cell.paragraphs[0]
    for i, line in enumerate(lines):
        if i:
            p = cell.add_paragraph()
        f = p.paragraph_format; f.space_after = Pt(0); f.space_before = Pt(0); f.line_spacing = 1.0
        r = p.add_run(line.rstrip() or " "); r.font.name = "Consolas"; r.font.size = Pt(size)
        r._r.get_or_add_rPr().get_or_add_rFonts().set(qn("w:cs"), "Consolas")
    after = doc.add_paragraph(); after.paragraph_format.space_after = Pt(4)
    return t


def method_source(path, display_id, max_lines=40):
    """The test method whose DisplayName starts with display_id, from the attribute line to its closing brace."""
    lines = path.read_text(encoding="utf-8").splitlines()
    start = next(i for i, l in enumerate(lines) if f'DisplayName = "{display_id}' in l)
    depth, out = 0, []
    for l in lines[start:]:
        out.append(l[4:] if l.startswith("    ") else l)
        depth += l.count("{") - l.count("}")
        if "{" in "".join(out) and depth == 0 and l.strip() == "}":
            break
    if len(out) > max_lines:
        out = out[:max_lines - 1] + ["    // … (rest of the test in the repository)"]
    return out


LAND = (9.6, 6.4)
PORT = (6.5, 8.0)

# ------------------------------------------------------------------ 0. facts of the Part 2 document kept as they are
COVER_SECT = copy.deepcopy(body.find(".//" + qn("w:sectPr")))     # the first section: cover, IP, contents, Part 1


def move_to_start(els):
    first = body[0]
    for e in els:
        first.addprevious(e)


def cover_para(text="", size=13, bold=True, space_before=0, space_after=0, caps=False):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    f = p.paragraph_format; f.space_before = Pt(space_before); f.space_after = Pt(space_after); f.line_spacing = 1.15
    if text:
        r = p.add_run(text.upper() if caps else text); r.bold = bold; r.font.size = Pt(size); r.font.name = "Times New Roman"
        r._r.get_or_add_rPr().get_or_add_rFonts().set(qn("w:cs"), "Times New Roman")
        r._r.get_or_add_rPr().get_or_add_rFonts().set(qn("w:hAnsi"), "Times New Roman")
        r.font.color.rgb = RGBColor(0, 0, 0)
    p._p.getparent().remove(p._p)
    return p


# ------------------------------------------------------------------ 1. English TDTU cover page, its own section
cover = [
    cover_para("VIETNAM GENERAL CONFEDERATION OF LABOUR", 13, space_before=6),
    cover_para("TON DUC THANG UNIVERSITY", 13),
    cover_para("FACULTY OF INFORMATION TECHNOLOGY", 13, space_after=30),
]
logo = cover_para(space_after=36)
logo.add_run().add_picture(a.logo, width=Inches(1.55))
cover.append(logo)
cover += [
    cover_para("LÊ XUÂN KHÁNH – 524H0055", 14),
    cover_para("NGÔ BÌNH MINH – 524H0169", 14, space_after=48),
    cover_para("SAIGONBITE", 26, space_after=2),
    cover_para("CLOUD-KITCHEN FOOD DELIVERY HUB", 18, space_after=30),
    cover_para("FINAL PROJECT REPORT", 16, space_after=4),
    cover_para("INTRODUCTION TO SOFTWARE ENGINEERING", 14, space_after=4),
    cover_para("Team G7 – Semester 1, 2026–2027 – Tier 4", 12, bold=False, space_after=40),
    cover_para("Instructor: Phạm Thái Kỳ Trung", 13, bold=False, space_after=64),
    cover_para("HO CHI MINH CITY, 2026", 13),
]
sect = copy.deepcopy(COVER_SECT)
for ref in sect.findall(qn("w:headerReference")) + sect.findall(qn("w:footerReference")):
    sect.remove(ref)
pb = OxmlElement("w:pgBorders"); pb.set(qn("w:offsetFrom"), "page")
for side in ("top", "left", "bottom", "right"):
    e = OxmlElement(f"w:{side}"); e.set(qn("w:val"), "thinThickSmallGap"); e.set(qn("w:sz"), "24")
    e.set(qn("w:space"), "24"); e.set(qn("w:color"), "1F3864"); pb.append(e)
sect.find(qn("w:pgMar")).addnext(pb)
last_ppr = cover[-1]._p.get_or_add_pPr(); last_ppr.append(sect)
move_to_start([p._p for p in cover])
# the template title page now starts page 1
first_sect = body.findall(".//" + qn("w:sectPr"))[1]
pg = OxmlElement("w:pgNumType"); pg.set(qn("w:start"), "1")
first_sect.find(qn("w:pgMar")).addnext(pg)

# ------------------------------------------------------------------ 2. title page, abstract, feedback log, FR36
set_para_text(find_para("Part 1 & Part 2:"), F.COVER_PART)
cov = doc.tables[0]
write_cell(cov.rows[1].cells[1], "Tier 4", bold=True)
write_cell(cov.rows[1].cells[2], F.VERSION)
write_cell(cov.rows[1].cells[3], F.DATE)
write_cell(doc.tables[1].rows[1].cells[0], F.ABSTRACT)

set_para_text(find_para("The table records the feedback"), F.FEEDBACK_INTRO)
fb = doc.tables[2]
clone_rows(fb, len(F.FEEDBACK_ROWS))
fill(fb, F.FEEDBACK_ROWS, size=8.5)

tier = find_para("Technology tier.")
for r in tier.runs:
    if F.TIER_OLD in r.text:
        r.text = r.text.replace(F.TIER_OLD, F.TIER_NEW)
        break
else:
    raise KeyError("tier sentence")
fr = doc.tables[6]
row36 = next(r for r in fr.rows if r.cells[0].text.strip() == "FR36")
write_cell(row36.cells[1], F.FR36_TEXT)

# ------------------------------------------------------------------ 3. keep References and the Appendix aside
tail, el = [], find_para("References", "Heading 1")._p
while el is not None and el.tag != qn("w:sectPr"):
    nxt = el.getnext(); tail.append(el); el.getparent().remove(el); el = nxt


def ptext(e):
    return Paragraph(e, doc._body).text.strip() if e.tag == qn("w:p") else ""


REF_HEAD = tail[0]
REF_ITEM = next(e for e in tail if ptext(e).startswith("1."))
APP_HEAD = next(e for e in tail if ptext(e) == "Appendix")
AI_HEAD = next(e for e in tail if ptext(e).startswith("Appendix B"))
AI_INTRO = next(e for e in tail if ptext(e).startswith("The Generative AI Usage Log"))
AI_TABLE = next(e for e in tail if e.tag == qn("w:tbl"))

# ------------------------------------------------------------------ Part 3
heading("Part 3: Implementation, Testing & Product Demo (30 marks)", 1)
para(C.P3_INTRO)

# 3.1
heading("3.1 Implementation Overview and Version Control", 2)
table_caption("Implementation overview.")
t = tpl_table(12)
for i, (k, v) in enumerate(C.OVERVIEW_ROWS):
    write_cell(t.rows[i + 1].cells[0], k, bold=True)
    write_cell(t.rows[i + 1].cells[1], v.replace("{DEPLOY}", DEPLOY))
para()
for lead, txt in C.PROCESS:
    para(txt.replace("`", ""), bold_lead=lead)
figure(DIAG / "p3_components.png", "Components as built: three projects, one per layer. Controllers reach the business services only "
       "through interfaces registered in the DI container; only the VNPay and PayPal strategies call an outside service.", 6.5, 5.0)
table_caption("Commits per student on main, counted by Git author (" + REF + "); see Roles in Git above.")
t = tpl_table(13, 2)
for i, (who, n, uc, comp) in enumerate(C.COMMIT_ROWS):
    n_val = str(K_COMMITS if "Khánh" in who else M_COMMITS)
    for j, v in enumerate((who, n_val, uc, comp)):
        write_cell(t.rows[i + 1].cells[j], v, bold=(j == 0), size=9)
if a.git_shot:
    figure(a.git_shot, "Commit history of main (git shortlog and git log). Counts are by Git author; section 3.1, Roles in Git, explains the UC1 commits.", 6.5, 5.6)
else:
    COUNT["fig"] += 1   # keeps the numbering of the next figures stable
para()
para("Complete CRUD of the two main use cases", bold_lead=None, keep=True).runs[0].bold = True
table_caption("Where each CRUD operation of UC1 (524H0055) and UC2 (524H0169) is implemented and tested.")
t = tpl_table(14, len(C.CRUD_ROWS), headers=["Operation", "UC1 Place and Manage Orders (524H0055)",
                                             "UC2 Manage Hubs & Capacity (524H0169)", "Tests (UC1 | UC2)"],
              widths=[0.75, 2.35, 2.1, 1.3])
fill(t, C.CRUD_ROWS, size=8.5)
para()
para("The two use cases step by step", bold_lead=None, keep=True).runs[0].bold = True
for title, steps in C.UC_FLOWS:
    para(title, bold_lead=None, keep=True).runs[0].bold = True
    for label, txt in steps:
        para(txt, bold_lead=(label + "  ") if label else None)
para()
table_caption("The three Tier 4 parts.")
t = tpl_table(14, len(C.TIER4_ROWS), headers=["Tier 4 part", "Owner", "Where in the code", "Evidence"],
              widths=[1.45, 0.8, 2.75, 1.5])
fill(t, C.TIER4_ROWS, size=8.5)

# 3.2
para()
heading("3.2 Detailed Design & Justification", 2)
para(C.DESIGN_INTRO)
table_caption("Part 2 design compared with the final implementation.")
t = tpl_table(14, len(C.DESIGN_ROWS), widths=[1.0, 1.65, 2.05, 1.8])
fill(t, C.DESIGN_ROWS, size=8.5)
section(True)
figure(DIAG / "p3_strategy.png", "Payment Strategy pattern as built. The dashed class is the Change Request; VnPayCheckoutStrategy is the live VNPay "
       "gateway, which falls back to the simulated VnPayStrategy without keys. The resolver receives every registered strategy, "
       "so neither change touched it.", *LAND)
section(True)
figure(DIAG / "p3_erd_accounts.png", "ER diagram read from SQL Server (part 1): accounts with table-per-type customers, hubs, catalogue, "
       "delivery areas and vouchers.", *LAND)
section(True)
figure(DIAG / "p3_erd_orders.png", "ER diagram read from SQL Server (part 2): orders with the price snapshot (S to Total), lines, "
       "status history and payments. Dashed tables are drawn in part 1.", *LAND)

# 3.3 one page
section(False)
heading("3.3 Change Request Impact Note", 2)
para("Owner: 524H0055 (payments). The Change Request tested the Strategy design of Part 2: a new payment method had to be added "
     "without editing the existing payment classes.", size=10)
table_caption("Change Request impact.")
t = tpl_table(15)
for i, (k, v) in enumerate(C.CR_ROWS):
    write_cell(t.rows[i + 1].cells[0], k, bold=True, size=9)
    write_cell(t.rows[i + 1].cells[1], v.replace("{CR_TEXT}", C.CR_TEXT), size=9)
para("Evidence – the file list of the Change Request commit (git show --stat):", size=9.5, keep=True, space_after=2)
code_block(CR_STAT.splitlines() if CR_STAT else ["(commit not found on " + REF + ")"], size=7.5)

# 3.4
section(True)
heading("3.4 QA & Testing Report", 2)
heading("3.4.1 Test Plan", 3)
for lead, txt in C.QA_TEXT:
    para(txt.format(nu=N_UNIT, ne=N_E2E, d=C.RUN_DATE), bold_lead=lead, size=10)
plan = TP.UNIT_UC1 + TP.UNIT_UC2 + TP.E2E + TP.MANUAL
table_caption(f"Test plan: {len(plan)} rows. Pass / fail comes from the TRX files of the runs on {C.RUN_DATE} and from the "
              "browser-check log.")
t = tpl_table(16, len(plan), widths=[0.62, 1.75, 1.95, 1.85, 1.75, 0.55, 1.13], header_size=8.5)
for i, (tid, desc, inp, exp, act, frbr) in enumerate(plan):
    v = verdict(tid)
    for j, val in enumerate((tid, desc, inp, exp, act if v == "Pass" else "–", v, frbr)):
        write_cell(t.rows[i + 1].cells[j], val, bold=(j == 0), size=7.5)

heading("3.4.2 Test Design Techniques: EP and BVA", 3)
for lead, txt in C.EPBVA_TEXT:
    para(txt, bold_lead=lead, size=10)
table_caption("Equivalence partitions and boundary values of every numeric threshold.")
t = tpl_table(17, widths=[0.75, 1.75, 2.95, 2.4, 1.75], header_size=8.5)
fill(t, C.EPBVA_ROWS, size=8)

section(False)
heading("3.4.3 Invalid Order-State Transition Tests", 3)
para(C.STATE_TEXT)
table_caption("Attempted transitions that BR15 forbids. All are rejected by OrderStateMachine, not by the user interface.")
t = tpl_table(18, len(C.STATE_ROWS), widths=[0.65, 1.15, 1.95, 2.0, 0.75])
for i, (sid, frm, to, actor, exp) in enumerate(C.STATE_ROWS):
    for j, val in enumerate((sid, frm, f"{to} – by {actor}", exp, verdict(sid))):
        write_cell(t.rows[i + 1].cells[j], val, bold=(j == 0), size=8.5)

heading("3.4.4 Execution Evidence", 3)
para(C.EVIDENCE_TEXT.format(n=N_UNIT, p=N_UNIT_PASS))
by_class = {}
for _, o, cls in UNIT:
    d = by_class.setdefault(cls, [0, 0]); d[0] += 1; d[1] += o == "Passed"
table_caption("Unit test results by test class (unit.trx).")
rows = [(cls, *C.TEST_CLASSES.get(cls, ("", "")), f"{p} / {n}") for cls, (n, p) in by_class.items()]
rows.sort(key=lambda r: (r[1], r[0]))
t = tpl_table(13, len(rows), headers=["Test class", "Owner", "What it covers", "Passed"], widths=[1.7, 0.9, 3.0, 0.9])
fill(t, rows, size=8.5)
figure(EV / "evidence-unit-console.png", f"dotnet test on the final code: {N_UNIT_PASS} of {N_UNIT} passed (end of the console log).", 6.5, 5.2)
figure(EV / "evidence-unit-html.png", "The same run in the HTML report of the VSTest logger (first results of the list).", 6.5, 6.0)

section(False)
heading("3.4.5 Automated Tests (Tier 4)", 3)
for lead, txt in C.E2E_TEXT:
    para(txt.format(n=N_E2E, p=N_E2E_PASS), bold_lead=lead)
if a.ci_run:
    p = para(bold_lead="Continuous integration run: "); link(p, a.ci_run)
table_caption("Playwright end-to-end tests.")
t = tpl_table(14, len(TP.E2E), headers=["Test", "Scenario", "Requirements", "Checked in the browser"], widths=[0.7, 2.1, 1.4, 2.3])
fill(t, [(r[0], r[1], r[5], r[3]) for r in TP.E2E], size=8.5)
para()
para("Source of E2E-02 (UC1 and Tier 4 a, owner 524H0055), tests/SaigonBite.E2E/OrderFlowTests.cs:", size=9.5, keep=True, space_after=2)
code_block(method_source(ROOT / "tests/SaigonBite.E2E/OrderFlowTests.cs", "E2E-02"), size=7)
para("Source of E2E-08 (UC2, owner 524H0169), tests/SaigonBite.E2E/AdminTests.cs:", size=9.5, keep=True, space_after=2)
code_block(method_source(ROOT / "tests/SaigonBite.E2E/AdminTests.cs", "E2E-08"), size=7)
figure(EV / "evidence-e2e-console.png", f"Execution log of tests/run-e2e.ps1: {N_E2E_PASS} of {N_E2E} Playwright tests passed.", 6.5, 5.0)
figure_pair(E2E / "screens/E2E-02-checkout.png", E2E / "screens/E2E-05-rejected.png",
            "Screenshots taken by the tests: E2E-02 checkout at 269,000 (left) and E2E-05, the server rejecting a stale cancel (right).")
if a.vnpay:
    doc.add_paragraph().add_run().add_break(docx.enum.text.WD_BREAK.PAGE)
    para("Tier 4 (a) on the live gateway (owner 524H0055). ", size=10, keep=True).runs[0].bold = True
    para("E2E-10 runs against the labelled VNPay simulation, because a test cannot complete the VNPay test page. The real Sandbox "
         "payment below was made by hand on the first hosted copy, which had the merchant keys and a public HTTPS address for the "
         "signed IPN. The IPN handler checks the signature, the amount and the order reference before it marks the payment Paid.",
         size=10, space_after=6)
    for img in a.vnpay:
        pic = doc.add_paragraph(); pic.alignment = WD_ALIGN_PARAGRAPH.CENTER
        pic.paragraph_format.keep_with_next = True; pic.paragraph_format.space_after = Pt(4)
        pic.add_run().add_picture(img, width=Inches(5.0))
    caption("fig", F.VNPAY_CAPTION.replace("Left:", "Top:").replace("Right:", "Bottom:"))

# 3.5
section(True)
heading("3.5 Requirements Traceability Matrix (RTM)", 2)
para(C.RTM_TEXT, size=10)
table_caption("Requirements traceability matrix: every FR and NFR of Part 1 with its final verdict.")
t = tpl_table(19, len(C.RTM), widths=[1.35, 0.8, 1.6, 2.6, 2.15, 1.1], header_size=8.5)
for i, (rid, req, uc, design, code, tests) in enumerate(C.RTM):
    v = verdict(tests)
    if rid == "FR36" and v == "Pass":
        v = "Pass (VNPay Sandbox; PayPal approval simulated)"
    write_cell(t.rows[i + 1].cells[0], [rid, req], size=7.5)
    t.rows[i + 1].cells[0].paragraphs[0].runs[0].bold = True
    for j, val in enumerate((uc, design, code, tests, v), start=1):
        write_cell(t.rows[i + 1].cells[j], val, size=7.5)
if a.paypal == "simulated":
    para(C.PAYPAL_NOTE, size=8.5, italic=True)

# 3.6
section(False)
heading("3.6 Deployment and Demonstration", 2)
p = para(bold_lead="Deployed link: "); link(p, DEPLOY) if DEPLOY.startswith("http") else p.add_run(DEPLOY)
para(C.HOSTING_TEXT, bold_lead="Hosting: ")
para(a.video, bold_lead="Video demo: ")
para(C.RUN_TEXT.replace("`", ""), bold_lead="Run it yourself: ")
figure(DIAG / "p3_deployment.png", "Deployment: browser, web server, SQL Server and the VNPay Sandbox (pay page, signed IPN, refund API); "
       "PayPal is called only when keys are set. The Playwright runner drives the same web server in the tests.", 6.5, 2.0)
para(C.DEMO_TEXT, bold_lead="Live demo. ")
if a.demo_shot:
    figure(a.demo_shot, F.DEMO_CAPTION, 6.5, 4.2)
section(True)
figure(SHOTS / "p3-r1.png", "Report R1 Revenue (owner 524H0055): revenue by brand category and payment method; Cancelled and "
       "Failed orders excluded (FR25).", *LAND)
section(True)
figure(SHOTS / "p3-r2.png", "Report R2 Hub Utilization (owner 524H0169): orders handled, average preparation time, current load "
       "and Quiet Kitchen discounts per hub; inactive Hub GV kept (FR26, A-07).", *LAND)
section(True)
figure(SHOTS / "p3-dashboard.png", "Tier 4 (b) admin dashboard (owner 524H0169): the same figures as R1 and R2, live hub load and "
       "the heavy-rain switch (FR37).", *LAND)

# ------------------------------------------------------------------ Lessons Learnt, Conclusions
section(False)
heading("Lessons Learnt", 1)
para("Each member wrote down what they learnt in the four stages of the project – requirements, design, implementation and testing – "
     "and in working as a team. The points are tied to the parts of this report where the reader can check them.")
for title, items in F.LESSONS:
    heading(title, 2)
    for lead, txt in items:
        para(txt, bold_lead=lead, space_after=6)


def page_break():
    p = doc.add_paragraph(); p.add_run().add_break(docx.enum.text.WD_BREAK.PAGE)


page_break()
heading("Conclusions and Recommendations", 1)
for lead, txt in F.CONCLUSIONS:
    para(txt, bold_lead=lead, space_after=6)

# ------------------------------------------------------------------ References and Appendix
page_break()
end_insert(REF_HEAD)
for txt in F.REFERENCES:
    item = copy.deepcopy(REF_ITEM); end_insert(item)
    set_para_text(Paragraph(item, doc._body), txt)
page_break()
end_insert(APP_HEAD)
heading("Appendix A: Contribution Statement", 2)
para(C.CONTRIB_TEXT)
PREFIX[0] = "A"; COUNT["tab"] = 0
t = tpl_table(20, len(C.CONTRIB_ROWS))
names = ["Lê Xuân Khánh", "Ngô Bình Minh"]
for i, row in enumerate(C.CONTRIB_ROWS):
    for j, v in enumerate(row):
        write_cell(t.rows[i + 1].cells[j], v, bold=(j == 0), size=9)
    write_cell(t.rows[i + 1].cells[3], ["", names[i], F.CONTRIB_DATE], size=9)
    t.rows[i + 1].cells[3].paragraphs[1].runs[0].italic = True
para("Signatures are typed by each member; by typing their name each member confirms the ownership above.", size=9, italic=True)
end_insert(AI_HEAD)
end_insert(AI_INTRO)
ai = copy.deepcopy(AI_TABLE); end_insert(ai)
ai_t = Table(ai, doc._body)
template_row = ai_t._tbl.findall(qn("w:tr"))[-1]
for row in C.AI_ROWS + F.AI_ROWS_FINAL:
    tr = copy.deepcopy(template_row); ai_t._tbl.append(tr)
    for j, v in enumerate(row):
        write_cell(ai_t.rows[-1].cells[j], v, size=8.5)
repeat_header(ai_t)

heading("Appendix C: Full-size Diagrams", 2)
PREFIX[0] = "C"; COUNT["fig"] = 0; COUNT["tab"] = 0
para(F.APPENDIX_C_TEXT)
table_caption("Where each diagram is shown and where its vector source is.")
t = tpl_table(13, len(F.APPENDIX_C_ROWS), headers=["Figure", "Diagram", "In the body", "Vector source"], widths=[0.6, 2.4, 1.5, 2.0])
fill(t, F.APPENDIX_C_ROWS, size=8.5)
UML = ROOT / "design/uml/out"
for path, text in ((UML / "usecase_overview.png", "Overall use case diagram (full size of Figure 2.1)."),
                   (UML / "state_order.png", "Order lifecycle state diagram (full size of Figure 2.7)."),
                   (DIAG / "p3_components.png", "Components as built (full size of Figure 3.1)."),
                   (DIAG / "p3_deployment.png", "Deployment as built (full size of Figure 3.11).")):
    section(True)
    figure(path, text, 9.6, 6.6)

doc.core_properties.title = "SaigonBite – Team G7 – Final report (v4.0)"
doc.core_properties.author = "Team G7 (524H0055, 524H0169)"
doc.core_properties.subject = "Introduction to Software Engineering, Sem01_2627, TDTU"
doc.save(a.out)
print("saved", a.out)
print(f"unit {N_UNIT_PASS}/{N_UNIT}, e2e {N_E2E_PASS}/{N_E2E}, manual {sum(r['pass'] for r in MANUAL.values())}/{len(MANUAL)}; "
      f"commits M={M_COMMITS} K={K_COMMITS} on {REF}; CR commit {CR_SHA or 'not found'}")
missing = [r[0] for r in plan if verdict(r[0]) != "Pass"] + [r[0] for r in C.RTM if verdict(r[5]) != "Pass"]
print("not passing / not run:", missing or "none")
