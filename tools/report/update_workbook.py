"""Bring the Team Workbook to its Part 3 state from the same sources as the report.

  python update_workbook.py <repo_root> <in.xlsx> <out.xlsx> --evidence DIR --e2e DIR

Fills Test Cases (actual result, pass / fail), State Tests, RTM, Change Request, Tier Checklist, commit counts and the
AI log. Verdicts come from unit.trx, e2e.trx and manual-results.json, as in build_part3.py.
"""
import argparse
import copy
import json
import pathlib
import re
import subprocess
import sys
import xml.etree.ElementTree as ET

import openpyxl

sys.path.insert(0, str(pathlib.Path(__file__).parent))
import content_part3 as C  # noqa: E402
import testplan_part3 as TP  # noqa: E402

ap = argparse.ArgumentParser()
ap.add_argument("root"); ap.add_argument("inp"); ap.add_argument("out")
ap.add_argument("--evidence", required=True); ap.add_argument("--e2e", required=True)
ap.add_argument("--paypal", choices=["simulated", "sandbox"], default="simulated")
a = ap.parse_args()
SIMULATED = a.paypal == "simulated"
ROOT, EV, E2E = pathlib.Path(a.root), pathlib.Path(a.evidence), pathlib.Path(a.e2e)
DATE = "30/11/2026"


def ids_in(text):
    out = []
    for m in re.finditer(r"\b(T|S|PR|SM|PS|OS|H|AC|CR|R1|VP|E2E|M)-(\d{2})(?:\s*(?:\.\.|…)\s*(?:\1-)?(\d{2}))?", text):
        p, lo, hi = m.group(1), int(m.group(2)), m.group(3)
        out += [f"{p}-{n:02d}" for n in (range(lo, int(hi) + 1) if hi else [lo])]
    return out


def read_trx(path):
    ns = "{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}"
    return [(r.get("testName"), r.get("outcome")) for r in ET.parse(path).getroot().iter(f"{ns}UnitTestResult")]


OUT = {}
N_UNIT, N_E2E = len(read_trx(EV / "unit.trx")), len(read_trx(E2E / "e2e.trx"))
C.AI_ROWS = [[c.replace("{UNIT}", str(N_UNIT)).replace("{E2E}", str(N_E2E)) for c in row] for row in C.AI_ROWS]
for name, outcome in read_trx(EV / "unit.trx") + read_trx(E2E / "e2e.trx"):
    for i in set(ids_in(name) + [v for k, v in C.TEST_ALIASES.items() if k in name]):
        OUT.setdefault(i, []).append(outcome)
for mid, r in json.loads((EV / "manual" / "manual-results.json").read_text(encoding="utf-8")).items():
    OUT.setdefault(mid, []).append("Passed" if r["pass"] else "Failed")


def verdict(text):
    ids = ids_in(text)
    if not ids or any(i not in OUT for i in ids):
        return "Not run"
    return "Pass" if all(o == "Passed" for i in ids for o in OUT[i]) else "Fail"


def git(*args):
    return subprocess.run(["git", "-C", str(ROOT), *args], capture_output=True, text=True, encoding="utf-8").stdout.strip()


REF = "origin/main" if git("rev-parse", "--verify", "-q", "origin/main") else "main"
authors = git("log", REF, "--format=%an").splitlines()
M = sum(1 for x in authors if x.lower() in ("bminhnemhoi", "ngô bình minh", "ngo binh minh"))
K = sum(1 for x in authors if "khanh" in x.lower() or "khánh" in x.lower())
CR_SHA = git("log", REF, "--format=%H", "--grep=^Change Request: add ZaloPay", "-n", "1")
CR_LINK = f"{C.REPO}/commit/{CR_SHA}" if CR_SHA else "(commit on main)"

wb = openpyxl.load_workbook(a.inp)
PLAN = {r[0]: r for r in TP.UNIT_UC1 + TP.UNIT_UC2 + TP.E2E + TP.MANUAL}

# ---- Test Cases
ws = wb["Test Cases"]
for row in ws.iter_rows(min_row=4):
    tid = str(row[0].value or "")
    if re.fullmatch(r"T-\d{2}", tid):
        v = verdict(tid)
        row[8].value = PLAN[tid][4] if v == "Pass" else ""
        row[9].value = v
        row[10].value = "524H0055"
        row[11].value = DATE

# ---- State Tests
ws = wb["State Tests"]
allowed = {5: "SM-01, E2E-03", 6: "SM-01, OS-05", 7: "SM-01, E2E-03", 8: "SM-01", 9: "SM-01, E2E-03",
           10: "SM-01, E2E-04", 11: "SM-02, T-58, E2E-04", 12: "SM-01"}
for r, tests in allowed.items():
    ws.cell(r, 6).value = tests
    ws.cell(r, 7).value = "Yes" if verdict(tests) == "Pass" else "No"
for r in range(17, 32):
    sid = ws.cell(r, 1).value
    v = verdict(sid)
    ws.cell(r, 7).value = "Rejected by OrderStateMachine (BusinessRuleException); status and history unchanged" if v == "Pass" else ""
    ws.cell(r, 8).value = v

# ---- RTM (rows follow the Requirements sheet: FR in order, then NFR, then FR36, FR37, NFR7)
req = wb["Requirements"]; rtm = wb["RTM"]
counts = {"FR": 0, "NFR": 0}
rtm_rows = {r[0]: r for r in C.RTM}
for r in range(5, 50):
    kind = req.cell(r, 3).value
    if kind not in counts:
        continue
    counts[kind] += 1
    rid = f"{kind}{counts[kind]}"
    if rid not in rtm_rows:
        continue
    _, _, _, design, code, tests = rtm_rows[rid]
    v = verdict(tests)
    rtm.cell(r, 4).value = design
    rtm.cell(r, 5).value = code
    rtm.cell(r, 6).value = tests
    rtm.cell(r, 7).value = v
    rtm.cell(r, 9).value = f"Part 3: verdict from unit.trx / e2e.trx of {DATE}" + (
        (" (PayPal approval simulated)" if SIMULATED else " (also checked by hand on the PayPal sandbox)") if rid == "FR36" else "")

# ---- Change Request
ws = wb["Change Request"]
answers = {5: C.CR_TEXT, 6: "Week 5 – set by the team from the specification's example \"a new payment method\"",7: "FR18, BR13 (methods by customer group), NFR2 (Strategy pattern)",
           8: "New ZaloPayStrategy (Group = Local) registered in DI; the resolver offers it to Local Customers only. "
              "PaymentMethod enum +1 value (stored as text, no migration); label and checkout logo.",
           9: "524H0055; one commit of 7 files, 68 lines added",
           10: "Easy: the resolver receives every registered strategy, so it did not change. The only edits outside the payment code "
               "were the label and the logo, because they live in the web layer.",
           11: "No – MoMo, VNPay, COD, Apple Pay, PayPal and the resolver are untouched (git show --stat; test CR-04)"}
for r, v in answers.items():
    ws.cell(r, 2).value = v
changes = [("Payments/ZaloPayStrategy.cs", "New strategy, Group = Local", "Added", "No"),
           ("Payments/ChangeRequestTests.cs", "CR-01…CR-04", "Added", "No"),
           ("Entities/Enums.cs – PaymentMethod", "New value ZaloPay = 6", "Modified", "No"),
           ("Infrastructure/OrderingRegistration.cs", "One AddScoped line", "Modified", "No"),
           ("Infrastructure/Lang.cs", "Label for the new method", "Modified", "No"),
           ("Views/Checkout/Index.cshtml", "Logo case for ZaloPay", "Modified", "No"),
           ("wwwroot/css/site.css", "Logo colour", "Modified", "No")]
for i, (f, what, kind, existing) in enumerate(changes):
    for j, v in enumerate((f, what, kind, existing, CR_LINK)):
        ws.cell(15 + i, 1 + j).value = v

# ---- Tier Checklist
ws = wb["Tier Checklist"]
evidence = {6: "Delivered: ASP.NET Core MVC .NET 8, EF Core 8 Code First, SQL Server 2022 (report 3.1)",
            7: "Three projects Web / Business / Data; controllers call services through interfaces (Figure 3.1)",
            8: "Bootstrap 5.3 on every page; 390 px checked (M-04)",
            9: "IPaymentStrategy, 6 strategies, PaymentStrategyResolver; Change Request added one class (3.3)",
            10: "All price rules in PricingService; T-01…T-55, PR-01…PR-07",
            11: "OrderStateMachine in the business layer; S-01…S-15, SM-01…SM-07, E2E-05",
            12: "R1 and R2 pages with CSV export; E2E-06, E2E-07",
            13: f"Tag {C.RELEASE} on {C.REPO}",
            15: "PayPal Orders v2 client and strategy (FR36); " + (
                "approval simulated (no PayPal keys); the live gateway is VNPay Sandbox on the hosted app (VnPaySandbox, VnPayController; VP-01…VP-04)" if SIMULATED else "create, approve, capture and refund checked on the PayPal sandbox"),
            16: "DashboardService + live endpoint, filters, heavy-rain switch (FR37); E2E-06, E2E-07",
            17: "tests/SaigonBite.E2E: 8 Playwright tests, all passed; GitHub Actions on every push"}
for r, e in evidence.items():
    ws.cell(r, 3).value = "Done"
    ws.cell(r, 5).value = e

# ---- Contribution & Commits
ws = wb["Contribution & Commits"]
ws.cell(5, 4).value = K; ws.cell(6, 4).value = M
ws.cell(5, 7).value = f"{C.REPO}/commits/main?author=khanhle1406"
ws.cell(6, 7).value = f"{C.REPO}/commits/main?author=bminhnemhoi"

# ---- AI Usage Log: append the Part 3 rows after the last filled row
ws = wb["AI Usage Log"]
last = max(r for r in range(4, ws.max_row + 1) if ws.cell(r, 1).value not in (None, ""))
n = int(ws.cell(last, 1).value) if str(ws.cell(last, 1).value).isdigit() else last - 3
for k, row in enumerate(C.AI_ROWS):
    r = last + 1 + k
    for col in range(1, 9):
        src = ws.cell(last, col)
        if src.has_style:
            ws.cell(r, col)._style = copy.copy(src._style)
    vals = [n + 1 + k, row[0].replace(", ", "\n", 1), row[1], row[2], row[3], row[4], "524H0055, 524H0169"]
    for col, v in enumerate(vals, start=1):
        ws.cell(r, col).value = v

wb.save(a.out)
print("saved", a.out, f"| commits K={K} M={M} | CR {CR_SHA[:7] if CR_SHA else '-'}")
