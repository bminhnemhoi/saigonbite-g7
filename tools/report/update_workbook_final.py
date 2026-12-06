"""Bring the Team Workbook of release v1.1.0 to its Final state: Feedback Log and the whole AI Usage Log.

  python update_workbook_final.py <in.xlsx> <part2_docx> <out.xlsx>

The other sheets were brought to v1.1.0 by 524H0055 and are kept as they are.
"""
import copy
import pathlib
import sys

import docx
import openpyxl

sys.path.insert(0, str(pathlib.Path(__file__).parent))
import content_part3 as C  # noqa: E402
import content_final as F  # noqa: E402

inp, part2, out = sys.argv[1:4]
wb = openpyxl.load_workbook(inp)

# ---- Feedback Log: header on row 4, data from row 5
SECTIONS = ["Cover, 1.1, 1.3, 1.4, 2.3–2.6, 3.1 (Table 3.4)", "1.5, 3.4.2, 3.4.3", "2.x figures, 3.1, 3.2, 3.6, Appendix C",
            "3.1 (Tables 3.3, 3.4), 3.5", "3.6, video", "3.2, 3.4.5 (E2E-09)", "1.1, 1.3 (FR36), 3.4, 3.4.5, 3.6"]
ws = wb["Feedback Log"]
style_row = [copy.copy(ws.cell(5, c)._style) for c in range(1, 7)]
for r in range(5, ws.max_row + 1):
    for c in range(1, 7):
        ws.cell(r, c).value = None
for i, (src, fb, change, done) in enumerate(F.FEEDBACK_ROWS):
    r = 5 + i
    for c, v in enumerate((src, fb, change, SECTIONS[i], done, None), start=1):
        ws.cell(r, c)._style = copy.copy(style_row[c - 1]); ws.cell(r, c).value = v

# ---- AI Usage Log: one list for the whole project
p2 = docx.Document(part2)
rows = [[c.text for c in r.cells] for r in p2.tables[15].rows[1:]]
rows += [[c.replace("{UNIT}", "160").replace("{E2E}", "11") for c in r] for r in C.AI_ROWS] + F.AI_ROWS_FINAL
ws = wb["AI Usage Log"]
style_row = [copy.copy(ws.cell(5, c)._style) for c in range(1, 9)]
for r in range(4, ws.max_row + 1):
    for c in range(1, 9):
        ws.cell(r, c).value = None
for k, row in enumerate(rows):
    r = 4 + k
    tool = row[0] if "\n" in row[0] else row[0].replace(", ", "\n", 1)
    who = "524H0055" if "(524H0055)" in row[1] else "524H0169" if "(524H0169)" in row[1] else "524H0055, 524H0169"
    for c, v in enumerate([k + 1, tool, row[1], row[2], row[3], row[4], who, None], start=1):
        ws.cell(r, c)._style = copy.copy(style_row[c - 1]); ws.cell(r, c).value = v

# ---- Test Cases: the three end-to-end tests added after Part 3 (verdicts from e2e.trx of the v1.1.0 run, 11/11 passed)
import testplan_part3 as TP  # noqa: E402
ws = wb["Test Cases"]
ids = [str(ws.cell(r, 1).value or "") for r in range(1, ws.max_row + 1)]
style = [copy.copy(ws.cell(ids.index("E2E-08") + 1, c)._style) for c in range(1, 13)]
META = {"E2E-09": ("Shared", "FR20, FR27, FR35", "BR15"), "E2E-10": ("UC1", "FR22, FR23", "BR16"), "E2E-11": ("Shared", "NFR3", "–")}
r = ws.max_row + 1
for row in TP.E2E:
    if row[0] not in META or row[0] in ids:
        continue
    uc, fr, br = META[row[0]]
    for c, v in enumerate([row[0], uc, fr, br, "Automated", row[1], row[2], row[3], row[4], "Pass", None, "07/12/2026"], start=1):
        ws.cell(r, c)._style = copy.copy(style[c - 1]); ws.cell(r, c).value = v
    r += 1

wb.save(out)
print("saved", out, "| feedback rows", len(F.FEEDBACK_ROWS), "| AI rows", len(rows))
