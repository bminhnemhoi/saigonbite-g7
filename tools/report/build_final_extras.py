"""Contribution Statement and Appendix (full Generative AI usage log) for the Final submission.

  python build_final_extras.py <template_docx> <part2_docx> <out_dir>

Both start from the SE report template, so fonts, table styles, header and footer match the report.
Writes TeamG7_Final_Contribution_Statement.docx and TeamG7_Final_Appendix.docx; docx2pdf.vbs turns them into PDF.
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
import content_final as F  # noqa: E402

TEMPLATE, PART2, OUT = sys.argv[1], sys.argv[2], pathlib.Path(sys.argv[3])
INK = RGBColor(0x1F, 0x29, 0x33)

UNIT, E2E = 160, 11        # from the TRX files of the v1.1.0 run (build_final.py prints them)
C.AI_ROWS = [[c.replace("{UNIT}", str(UNIT)).replace("{E2E}", str(E2E)) for c in row] for row in C.AI_ROWS]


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


# ---------------------------------------------------------------- Contribution Statement
d, tpl = fresh()
d.add_paragraph("Contribution Statement – Final Submission", style="Heading 1")
para(d, "SaigonBite – Cloud-Kitchen Food Delivery Hub · Team G7 · Introduction to Software Engineering, Sem01_2627 · "
        "Instructor: Phạm Thái Kỳ Trung · release v1.1.0", size=10, after=10)
para(d, C.CONTRIB_TEXT, size=10.5, after=8)
t = table_from(d, tpl, 20, len(C.CONTRIB_ROWS))
names = ["Lê Xuân Khánh", "Ngô Bình Minh"]
for i, (who, ucs, comps) in enumerate(C.CONTRIB_ROWS):
    cell(t.rows[i + 1].cells[0], who, bold=True, size=9)
    cell(t.rows[i + 1].cells[1], ucs, size=9)
    cell(t.rows[i + 1].cells[2], comps, size=9)
    cell(t.rows[i + 1].cells[3], ["", names[i], F.CONTRIB_DATE], size=9.5)
    t.rows[i + 1].cells[3].paragraphs[1].runs[0].italic = True
para(d, "", after=2)
para(d, "Shared work", bold=True, size=11, after=2)
para(d, "Tier 4 (c) Playwright end-to-end tests: harness and E2E-06 to E2E-08 by 524H0169; E2E-01 to E2E-05 and E2E-09 to E2E-11 "
        "by 524H0055. GitHub Actions, the Somee and Azure deployments and release v1.1.0 by 524H0055. The consolidated Final report "
        "by 524H0169; each member wrote and checked their own Lessons Learnt. The 9-minute Final demo video by 524H0169. Each member reviews the report and the video before submission.", size=10)
para(d, "Evidence", bold=True, size=11, after=2)
para(d, f"Commit history of {C.REPO} (main and tag v1.1.0, commit 9f8696e); test results in docs/part3/evidence; the sections of "
        "TeamG7_Final_Report.pdf listed above.", size=10)
para(d, "Signatures are typed by each member; by typing their name each member confirms the ownership above.", size=9)
d.core_properties.title = "SaigonBite – Team G7 – Final Contribution Statement"
d.core_properties.author = "Team G7 (524H0055, 524H0169)"
d.save(str(OUT / "TeamG7_Final_Contribution_Statement.docx"))

# ---------------------------------------------------------------- Appendix: Generative AI usage log, whole project
p2 = docx.Document(PART2)
old = [[c.text.replace("\n", ", ") if k == 0 else c.text for k, c in enumerate(r.cells)] for r in p2.tables[15].rows[1:]]
rows = [("Parts 1 and 2", r) for r in old] + [("Part 3", r) for r in C.AI_ROWS] + [("Final", r) for r in F.AI_ROWS_FINAL]
d, tpl = fresh()
d.add_paragraph("Appendix – Generative AI Usage Log", style="Heading 1")
para(d, "SaigonBite · Team G7 · Introduction to Software Engineering, Sem01_2627 · Final submission", size=10, after=10)
para(d, "Section 7 of the specification allows Generative AI for brainstorming and refining work if every use is declared. "
        f"The table lists all {len(rows)} uses over the project, in order: Parts 1 and 2 ({len(old)}), Part 3 ({len(C.AI_ROWS)}) and "
        f"the Final ({len(F.AI_ROWS_FINAL)}). The team reviewed every AI-assisted output, ran the tests on it and remains responsible "
        "for the submitted work. The same table is Appendix B of TeamG7_Final_Report.pdf.", size=10.5, after=8)
for stage in ("Parts 1 and 2", "Part 3", "Final"):
    part = [r for s, r in rows if s == stage]
    d.add_paragraph(stage, style="Heading 2")
    t = table_from(d, tpl, 21, len(part))
    for i, row in enumerate(part):
        for j, v in enumerate(row):
            cell(t.rows[i + 1].cells[j], v, size=8.5)
d.core_properties.title = "SaigonBite – Team G7 – Final Appendix (Generative AI usage log)"
d.core_properties.author = "Team G7 (524H0055, 524H0169)"
d.save(str(OUT / "TeamG7_Final_Appendix.docx"))
print("saved", OUT, len(rows), "AI rows")
