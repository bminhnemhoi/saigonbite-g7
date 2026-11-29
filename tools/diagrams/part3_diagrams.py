"""Part 3 diagrams of the system as built, in plain UML style (black on white, no colour), rendered with Graphviz.
The ER diagram is read from the live SQL Server database, so it shows the real schema created by the EF Core migration.

Usage: python part3_diagrams.py <out_dir> [server] [database]
"""
import html
import pathlib
import subprocess
import sys

OUT = pathlib.Path(sys.argv[1])
SERVER = sys.argv[2] if len(sys.argv) > 2 else "localhost"
DATABASE = sys.argv[3] if len(sys.argv) > 3 else "SaigonBite"
OUT.mkdir(parents=True, exist_ok=True)

GRAPH = 'graph [fontname="Arial", fontsize=11, bgcolor="white", pad=0.3, nodesep=0.45, ranksep=0.55, splines=ortho];\n' \
        'node [fontname="Arial", fontsize=11, color="black", fontcolor="black"];\n' \
        'edge [fontname="Arial", fontsize=10, color="black", fontcolor="black", arrowsize=0.8];\n'


def render(name, dot, dpi=220):
    (OUT / f"{name}.dot").write_text(dot, encoding="utf-8")
    for fmt, extra in (("svg", []), ("png", [f"-Gdpi={dpi}"])):
        r = subprocess.run(["dot", f"-T{fmt}", *extra], input=dot.encode("utf-8"), capture_output=True)
        if r.returncode:
            raise SystemExit(r.stderr.decode())
        (OUT / f"{name}.{fmt}").write_bytes(r.stdout)
    print("rendered", name)


def esc(s):
    return html.escape(s, quote=True)


def uml_class(name, stereo=None, attrs=(), ops=(), note=None, dashed=False):
    """A UML class box with name, attribute and operation compartments."""
    head = (f'<TR><TD BORDER="0"><I>&laquo;{esc(stereo)}&raquo;</I></TD></TR>' if stereo else "") + \
           f'<TR><TD BORDER="0"><B>{esc(name)}</B></TD></TR>'
    a = "".join(f'<TR><TD BORDER="0" ALIGN="LEFT">{esc(x)}</TD></TR>' for x in attrs) or '<TR><TD BORDER="0"> </TD></TR>'
    o = None if ops is None else ("".join(f'<TR><TD BORDER="0" ALIGN="LEFT">{esc(x)}</TD></TR>' for x in ops)
                                  or '<TR><TD BORDER="0"> </TD></TR>')
    n = f'<TR><TD BORDER="0"><FONT POINT-SIZE="9">{esc(note)}</FONT></TD></TR>' if note else ""
    style = ' STYLE="DASHED"' if dashed else ""
    return (f'"{name}" [shape=plain, label=<<TABLE BORDER="1"{style} CELLBORDER="0" CELLSPACING="0" CELLPADDING="3">'
            f'<TR><TD><TABLE BORDER="0" CELLSPACING="0">{head}{n}</TABLE></TD></TR>'
            f'<TR><TD SIDES="T" BORDER="1"><TABLE BORDER="0" CELLSPACING="0">{a}</TABLE></TD></TR>'
            + (f'<TR><TD SIDES="T" BORDER="1"><TABLE BORDER="0" CELLSPACING="0">{o}</TABLE></TD></TR>' if o is not None else "")
            + '</TABLE>>];\n')


# ------------------------------------------------------------------ 1. components (layers) as built
def q(s):
    return '"' + s.replace("\n", "\\n") + '"'


def components():
    """Three projects as UML components; the business layer in two rows so the text stays readable when printed."""
    web = ["Controllers\n(Account, Hubs, Cart, Checkout,\nOrders, Kitchen, Shipper, Admin)", "Razor views\n(Bootstrap 5, EN / VI)",
           "Infrastructure\n(cookie auth, roles, Lang,\nsession cart, DI)"]
    bus1 = ["PricingService\n(BR1-BR12)", "OrderService\n(UC1)", "OrderStateMachine\n(BR15)", "Payment strategies\n+ resolver (BR13, BR14)"]
    bus2 = ["HubService, HubLoadService\n(UC2)", "Report services R1, R2\n+ DashboardService", "AccountService, Catalog,\nSettings"]
    data = ["SaigonBiteDbContext\n(EF Core 8, Code First)", "Entities + migrations"]
    paypal = "Payment gateway sandboxes\nVNPay (pay page, IPN, refund)\nPayPal (Orders v2)"
    dot = "digraph G {\n" + GRAPH.replace("nodesep=0.45", "nodesep=0.3").replace("ranksep=0.55", "ranksep=0.65")
    dot += "rankdir=TB; compound=true;\n"
    dot += 'node [shape=component, margin="0.12,0.06"];\n'
    dot += 'subgraph cluster_web { label="SaigonBite.Web  (presentation: ASP.NET Core MVC)"; labeljust=l;\n' + "; ".join(map(q, web)) + "; }\n"
    dot += 'subgraph cluster_bus { label="SaigonBite.Business  (business rules BR1-BR18)"; labeljust=l;\n'
    dot += "; ".join(map(q, bus1 + bus2)) + ";\n"
    dot += "".join(f"{q(a)} -> {q(b)} [style=invis];\n" for a, b in zip(bus1, bus2)) + "}\n"
    dot += 'subgraph cluster_data { label="SaigonBite.Data  (data access)"; labeljust=l;\n' + "; ".join(map(q, data)) + "; }\n"
    dot += '"SQL Server 2022" [shape=cylinder];\n' + f"{q(paypal)} [shape=box3d];\n"
    dot += f'{q(web[1])} -> {q(bus1[1])} [lhead=cluster_bus, ltail=cluster_web];\n'
    dot += f"{q(bus2[1])} -> {q(data[0])} [ltail=cluster_bus, lhead=cluster_data];\n"
    dot += f'{q(data[0])} -> "SQL Server 2022";\n'
    dot += f'{q(bus2[2])} -> {q(paypal)} [ltail=cluster_bus, style=dashed, xlabel="HTTPS (VNPay and PayPal strategies only)  "];\n'
    dot += "}\n"
    render("p3_components", dot)


# ------------------------------------------------------------------ 2. payment Strategy as built, with the Change Request
def strategy():
    """Interfaces on top, the strategies in one row below. Simple strategies show only their group (operations compartment suppressed)."""
    dot = "digraph G {\n" + GRAPH.replace("nodesep=0.45", "nodesep=0.25").replace("ranksep=0.55", "ranksep=0.6") + "rankdir=BT;\n"
    dot += uml_class("OrderService", None, ["- payments : IPaymentStrategyResolver"], ["+ PlaceAsync(...)", "+ CancelAsync(...)"])
    dot += uml_class("IPaymentStrategyResolver", "interface", [], ["+ AvailableFor(type)", "+ Resolve(method, type, total)", "+ Get(method)"])
    dot += uml_class("PaymentStrategyResolver", None, ["- strategies : IEnumerable<IPaymentStrategy>"], ["+ Resolve(...)  // BR13, BR14"])
    dot += uml_class("IPaymentStrategy", "interface", ["+ Method : PaymentMethod", "+ Group : CustomerType?"],
                     ["+ PayAsync(order, context)", "+ RefundAsync(payment)"])
    dot += uml_class("IApprovalPaymentStrategy", "interface", [], ["+ CaptureAsync(payment)"])
    for n, g in (("MoMoStrategy", "Group = Local"), ("VnPayStrategy", "Group = Local"), ("CashOnDeliveryStrategy", "Group = both"),
                 ("ApplePayStrategy", "Group = Tourist")):
        dot += uml_class(n, None, [g], None)
    dot += uml_class("ZaloPayStrategy", "Change Request", ["Group = Local"], None, dashed=True)
    dot += uml_class("VnPayCheckoutStrategy", None, ["Group = Local", "- sandbox : VnPaySandbox"], None)
    dot += uml_class("VnPaySandbox", None, ["- options : TmnCode, HashSecret"],
                     ["+ Start(order, clientIp)", "+ ReadNotification(query)", "+ RefundAsync(payment)"])
    dot += uml_class("PayPalSandboxStrategy", None, ["Group = Tourist", "- client : IPayPalClient"], None)
    dot += uml_class("IPayPalClient", "interface", [], ["+ CreateOrderAsync(...)", "+ CaptureOrderAsync(id)", "+ RefundCaptureAsync(id)"])
    real = "arrowhead=empty, style=dashed"
    dot += f'"PaymentStrategyResolver" -> "IPaymentStrategyResolver" [{real}];\n'
    dot += '"IPaymentStrategyResolver" -> "OrderService" [dir=back, arrowtail=vee, style=dashed, xlabel="uses "];\n'
    dot += '"PaymentStrategyResolver" -> "IPaymentStrategy" [arrowhead=vee, arrowtail=odiamond, dir=both, xlabel="1..* "];\n'
    dot += '"IApprovalPaymentStrategy" -> "IPaymentStrategy" [arrowhead=empty];\n'
    for n in ("MoMoStrategy", "VnPayStrategy", "CashOnDeliveryStrategy", "ApplePayStrategy", "ZaloPayStrategy", "VnPayCheckoutStrategy"):
        dot += f'"{n}" -> "IPaymentStrategy" [{real}];\n'
    dot += f'"PayPalSandboxStrategy" -> "IApprovalPaymentStrategy" [{real}];\n'
    dot += '"IPayPalClient" -> "PayPalSandboxStrategy" [dir=back, arrowtail=vee, style=dashed];\n'
    dot += '"VnPaySandbox" -> "VnPayCheckoutStrategy" [dir=back, arrowtail=vee, style=dashed, xlabel="keys set "];\n'
    dot += '"VnPayStrategy" -> "VnPayCheckoutStrategy" [dir=back, arrowtail=vee, style=dashed, xlabel="no keys "];\n'
    dot += ('{rank=same; "MoMoStrategy"; "VnPayStrategy"; "CashOnDeliveryStrategy"; "ApplePayStrategy"; "ZaloPayStrategy"; '
            '"PaymentStrategyResolver"}\n')
    dot += '{rank=same; "VnPayCheckoutStrategy"; "PayPalSandboxStrategy"}\n'
    dot += '{rank=same; "IPaymentStrategy"; "IPaymentStrategyResolver"}\n'
    dot += "}\n"
    render("p3_strategy", dot)


# ------------------------------------------------------------------ 3. ERD read from SQL Server, in two parts
ERD_PARTS = {
    "p3_erd_accounts": ["Users", "Customers", "LocalCustomerProfiles", "TouristProfiles", "Hubs", "HubBrands", "Brands", "MenuItems",
                        "DeliveryAreas", "HubDistances", "Vouchers", "SystemSettings"],
    "p3_erd_orders": ["Orders", "OrderLines", "OrderStatusHistory", "Payments"],
}


def erd():
    q_cols = ("SET NOCOUNT ON; SELECT c.TABLE_NAME, c.COLUMN_NAME, c.DATA_TYPE, ISNULL(CAST(c.CHARACTER_MAXIMUM_LENGTH AS varchar),''), "
              "c.IS_NULLABLE, ISNULL(CAST(c.NUMERIC_PRECISION AS varchar),''), ISNULL(CAST(c.NUMERIC_SCALE AS varchar),'') "
              "FROM INFORMATION_SCHEMA.COLUMNS c JOIN INFORMATION_SCHEMA.TABLES t ON t.TABLE_NAME=c.TABLE_NAME AND t.TABLE_TYPE='BASE TABLE' "
              "WHERE c.TABLE_NAME <> '__EFMigrationsHistory' ORDER BY c.TABLE_NAME, c.ORDINAL_POSITION;")
    rows = sql(q_cols)
    pk = {(r[0], r[1]) for r in sql("SET NOCOUNT ON; SELECT ku.TABLE_NAME, ku.COLUMN_NAME FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc "
                                     "JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE ku ON tc.CONSTRAINT_NAME=ku.CONSTRAINT_NAME "
                                     "WHERE tc.CONSTRAINT_TYPE='PRIMARY KEY';")}
    fks = sql("SET NOCOUNT ON; SELECT tp.name, cp.name, tr.name FROM sys.foreign_keys fk "
              "JOIN sys.foreign_key_columns fkc ON fk.object_id=fkc.constraint_object_id "
              "JOIN sys.tables tp ON fkc.parent_object_id=tp.object_id "
              "JOIN sys.columns cp ON fkc.parent_object_id=cp.object_id AND fkc.parent_column_id=cp.column_id "
              "JOIN sys.tables tr ON fkc.referenced_object_id=tr.object_id;")
    fkcols = {(a, b) for a, b, _ in fks}
    tables = {}
    for t, c, typ, length, nullable, prec, scale in rows:
        if typ in ("nvarchar", "varchar"):
            typ = f"{typ}({'max' if length == '-1' else length})"
        elif typ == "decimal":
            typ = f"decimal({prec},{scale})"
        tables.setdefault(t, []).append((c, typ, nullable == "YES"))
    assert sorted(sum(ERD_PARTS.values(), [])) == sorted(tables), "every table must be in one ERD part"

    def box(t, cols, stub=False):
        if stub:   # a table drawn in the other part: name and key only
            cols = [c for c in cols if (t, c[0]) in pk]
        cells = "".join(
            f'<TR><TD ALIGN="LEFT" BORDER="0">{"PK " if (t, c) in pk else ""}{"FK" if (t, c) in fkcols and not stub else ""}</TD>'
            f'<TD ALIGN="LEFT" BORDER="0">{"<B>" + esc(c) + "</B>" if (t, c) in pk else esc(c)}</TD>'
            f'<TD ALIGN="LEFT" BORDER="0"><FONT POINT-SIZE="9">{esc(typ)}{" NULL" if nul else ""}</FONT></TD></TR>'
            for c, typ, nul in cols)
        style = ' STYLE="DASHED"' if stub else ""
        title = esc(t) + (' <FONT POINT-SIZE="8">(other part)</FONT>' if stub else "")
        return (f'"{t}" [shape=plain, label=<<TABLE BORDER="1"{style} CELLBORDER="0" CELLSPACING="0" CELLPADDING="2">'
                f'<TR><TD COLSPAN="3" BORDER="1" SIDES="B"><B>{title}</B></TD></TR>{cells}</TABLE>>];\n')

    for name, part in ERD_PARTS.items():
        stubs = sorted({p for c, _, p in fks if c in part and p not in part})
        dot = "digraph G {\n" + GRAPH.replace("splines=ortho", "splines=true") + "rankdir=LR; nodesep=0.25; ranksep=0.7;\n"
        for t in part:
            dot += box(t, tables[t])
        for t in stubs:
            dot += box(t, tables[t], stub=True)
        seen = set()
        for child, col, parent in fks:
            if child in part and (parent in part or parent in stubs) and (child, parent, col) not in seen:
                seen.add((child, parent, col))
                dot += f'"{child}" -> "{parent}" [arrowhead=tee, arrowtail=crow, dir=both, label="{col}", fontsize=8];\n'
        dot += "}\n"
        render(name, dot, dpi=200)
        print(name, "tables:", len(part), "stubs:", len(stubs), "foreign keys:", len(seen))


def sql(query):
    r = subprocess.run(["sqlcmd", "-S", SERVER, "-E", "-C", "-d", DATABASE, "-h", "-1", "-W", "-s", "|", "-Q", query],
                       capture_output=True, text=True, encoding="utf-8")
    if r.returncode:
        raise SystemExit(r.stderr)
    return [tuple(x.strip() for x in line.split("|")) for line in r.stdout.splitlines() if "|" in line]


# ------------------------------------------------------------------ 4. deployment
def deployment():
    # ortho splines place edge labels badly when edges cross; plain splines keep each label on its edge
    dot = "digraph G {\n" + GRAPH.replace("splines=ortho", "splines=spline").replace("ranksep=0.55", "ranksep=1.1") + "rankdir=LR;\n"
    dot += 'node [shape=box3d];\n'
    web = '"Web server: Somee (IIS, ASP.NET Core Module)\\nor Kestrel on a dev machine\\nSaigonBite.Web .NET 8"'
    dot += (f'"Browser\\n(Edge / Chrome, desktop and 390 px)" -> {web} [label="  HTTPS"];\n'
            f'{web} -> "SQL Server\\ndatabase SaigonBite" [label="  EF Core (TDS)"];\n'
            f'"Browser\\n(Edge / Chrome, desktop and 390 px)" -> "VNPay Sandbox\\nsandbox.vnpayment.vn" [label="  redirect to the pay page"];\n'
            f'"VNPay Sandbox\\nsandbox.vnpayment.vn" -> {web} [label="  IPN, signed (HMAC-SHA512)"];\n'
            f'{web} -> "VNPay Sandbox\\nsandbox.vnpayment.vn" [label="  refund API"];\n'
            f'{web} -> "PayPal sandbox\\napi-m.sandbox.paypal.com" [style=dashed, label="  HTTPS, OAuth2 (only with keys)"];\n'
            f'"Playwright test runner\\n(Microsoft Edge, headless)" -> {web} [style=dashed, label="  E2E-01..08"];\n')
    dot += "}\n"
    render("p3_deployment", dot)


if __name__ == "__main__":
    components()
    strategy()
    erd()
    deployment()
