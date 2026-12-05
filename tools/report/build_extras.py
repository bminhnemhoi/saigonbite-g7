"""One-page Contribution Statement and the Appendix (Generative AI usage log) for the Part 3 submission.

  python build_extras.py <template_docx> <out_dir>

Both start from the SE report template, so fonts, table styles, header and footer match the report.
Writes TeamG7_Part3_Contribution_Statement.docx and TeamG7_Part3_Appendix.docx; docx2pdf.vbs turns them into PDF.
"""
import copy
import pathlib
import sys

import docx
from docx.oxml.ns import qn
from docx.shared import Pt, RGBColor
from docx.table import Table

sys.path.insert(0, str(pathlib.Path(__file__).parent))
import content_part3 as C  # noqa: E402

TEMPLATE, OUT = sys.argv[1], pathlib.Path(sys.argv[2])
INK = RGBColor(0x1F, 0x29, 0x33)

# test counts in the AI log come from facts.json, which build_part3.py writes next to these files
_facts = OUT / "facts.json"
if _facts.exists():
    import json
    _f = json.loads(_facts.read_text(encoding="utf-8"))
    C.AI_ROWS = [[c.replace("{UNIT}", str(_f["unit_total"])).replace("{E2E}", str(_f["e2e_total"])) for c in row] for row in C.AI_ROWS]
if any("{UNIT}" in c or "{E2E}" in c for row in C.AI_ROWS for c in row):
    sys.exit("facts.json with the test counts is missing; run build_part3.py --facts first")


def fresh():
    d = docx.Document(TEMPLATE)
    body = d.element.body
    for el in list(body):
        if el.tag != qn("w:sectPr"):
            body.remove(el)
    for s in d.sections:                     # template footer "SE Report Template | Team XX" -> our team
        for part in (s.footer, s.first_page_footer, s.even_page_footer):
            for t in part._element.iter(qn("w:t")):
                if t.text:
                    t.text = t.text.replace("Template  |", " |").replace("Template", "").replace("XX", "G7")   # the footer text is split over runs
    return d, docx.Document(TEMPLATE)


def table_from(d, tpl, index, n_rows):
    tbl = copy.deepcopy(tpl.tables[index]._tbl)
    d.element.body.find(qn("w:sectPr")).addprevious(tbl)
    t = Table(tbl, d._body)
    rows = tbl.findall(qn("w:tr"))
    for r in rows[1:]:
        tbl.remove(r)
    for _ in range(n_rows):
        tbl.append(copy.deepcopy(rows[1]))
    return t


def cell(c, lines, bold=False, size=9.5):
    lines = lines if isinstance(lines, list) else [lines]
    ppr = c.paragraphs[0]._p.pPr
    for p in list(c.paragraphs):
        p._p.getparent().remove(p._p)
    for line in lines:
        p = c.add_paragraph()
        if ppr is not None:
            p._p.insert(0, copy.deepcopy(ppr))
        r = p.add_run(line); r.bold = bold or None; r.italic = None; r.font.size = Pt(size); r.font.color.rgb = INK


def para(d, text, bold=False, size=11, align=None, after=6):
    p = d.add_paragraph(); r = p.add_run(text); r.bold = bold or None; r.font.size = Pt(size)
    p.paragraph_format.space_after = Pt(after)
    if align is not None:
        p.alignment = align
    return p


# ---------------------------------------------------------------- Contribution Statement (one page)
d, tpl = fresh()
d.add_paragraph("Contribution Statement – Part 3", style="Heading 1")
para(d, "SaigonBite – Cloud-Kitchen Food Delivery Hub · Team G7 · Introduction to Software Engineering, Sem01_2627 · "
        "Instructor: Phạm Thái Kỳ Trung", size=10, after=10)
para(d, C.CONTRIB_TEXT, size=11, after=8)
t = table_from(d, tpl, 20, len(C.CONTRIB_ROWS))
for i, (who, ucs, comps) in enumerate(C.CONTRIB_ROWS):
    cell(t.rows[i + 1].cells[0], who, bold=True)
    cell(t.rows[i + 1].cells[1], ucs)
    cell(t.rows[i + 1].cells[2], comps)
    cell(t.rows[i + 1].cells[3], ["", "", "", "……………………………………", "Date: ……… /11/2026"])
para(d, "", after=4)
para(d, "Shared work", bold=True, size=11, after=2)
para(d, "Tier 4 (c) Playwright end-to-end tests: harness and E2E-06 to E2E-08 by 524H0169, E2E-01 to E2E-05 by 524H0055. "
        "GitHub Actions workflow and the Azure deployment by 524H0055. Report, slides and video reviewed by both members.", size=10.5)
para(d, "Evidence", bold=True, size=11, after=2)
para(d, f"Commit history of {C.REPO} (main and tag {C.RELEASE}); test results in docs/part3/evidence; sections of "
        "TeamG7_Part3_Report.pdf as listed above.", size=10.5)
d.core_properties.title = "SaigonBite – Team G7 – Part 3 Contribution Statement"
d.core_properties.author = "Team G7 (524H0055, 524H0169)"
d.save(str(OUT / "TeamG7_Part3_Contribution_Statement.docx"))

# ---------------------------------------------------------------- Appendix: Generative AI usage log
d, tpl = fresh()
d.add_paragraph("Appendix – Generative AI Usage Log (Part 3)", style="Heading 1")
para(d, "SaigonBite · Team G7 · Introduction to Software Engineering, Sem01_2627", size=10, after=10)
para(d, "Section 7 of the specification allows Generative AI for brainstorming and refining work if every use is declared. "
        "The table lists how the team used it in Part 3. The team reviewed every AI-assisted output, ran the tests on it and "
        "remains responsible for the submitted work. The same table is Appendix B of TeamG7_Part3_Report.pdf.", size=11, after=8)
t = table_from(d, tpl, 21, len(C.AI_ROWS))
for i, row in enumerate(C.AI_ROWS):
    for j, v in enumerate(row):
        cell(t.rows[i + 1].cells[j], v, size=9.5)
d.core_properties.title = "SaigonBite – Team G7 – Part 3 Appendix (Generative AI usage log)"
d.core_properties.author = "Team G7 (524H0055, 524H0169)"
d.save(str(OUT / "TeamG7_Part3_Appendix.docx"))
print("saved", OUT)
