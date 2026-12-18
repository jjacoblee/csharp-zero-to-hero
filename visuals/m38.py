from lib import *


def db(name, color=BLUE, w=3.2, h=1.6, at=(0, 0), rows=()):
    """A database drawn as a panel with a title and a few table names."""
    panel = RoundedRectangle(corner_radius=0.14, width=w, height=h, stroke_color=color, stroke_width=2,
                             fill_color=color, fill_opacity=0.10)
    title = label(name, 18, color).next_to(panel.get_top(), DOWN, buff=0.14)
    body = VGroup(*[mono(r, 15, FG) for r in rows]).arrange(DOWN, buff=0.1, aligned_edge=LEFT)
    if rows:
        body.next_to(title, DOWN, buff=0.18)
    g = VGroup(panel, title, body).move_to([at[0], at[1], 0])
    g.panel, g.title, g.rows = panel, title, body
    return g


def server(name, at, w, h, color=DIM):
    r = DashedVMobject(RoundedRectangle(corner_radius=0.18, width=w, height=h, stroke_color=color, stroke_width=1.5), num_dashes=60)
    t = label(name, 16, color).next_to(r, UP, buff=0.08).align_to(r, LEFT)
    return VGroup(r, t).move_to([at[0], at[1] + 0.15, 0])


class M38E1(Deep):
    title = "38 · Exercise 1 · Database names are configuration"
    goal = "The MES reads ERP_TEST on the test server and ERP_PROD in the plant."
    parts = ["Names in the code", "A synonym per environment", "Remember"]

    def story(self):
        self.part()
        code = mono("SELECT ... FROM ERP_PROD.dbo.Stock", 20, FG).move_to([0, 1.5, 0])
        self.show(code)
        copies = VGroup(*[mono("ERP_PROD.dbo." + t, 16, ORANGE) for t in ("Stock", "Postings", "Stock", "Orders", "Stock")])
        copies.arrange(DOWN, buff=0.12).move_to([0, -0.1, 0])
        self.show(copies)
        self.say("The database name is written in every query. Forty of them.")
        self.warn("Deploy to test: forty edits. Forget one, and the test system reads PRODUCTION stock.")

        self.part()
        mes = db("MES", BLUE, w=3.4, h=2.0, at=(-4.0, 0.3), rows=["dbo.ErpStock", "dbo.ErpPostings"])
        test = db("ERP_TEST", TEAL, w=2.8, h=1.3, at=(3.4, 1.2), rows=["dbo.Stock"])
        prod = db("ERP_PROD", ORANGE, w=2.8, h=1.3, at=(3.4, -0.8), rows=["dbo.Stock"])
        self.show(mes, test, prod)
        self.say("The code says dbo.ErpStock. A synonym says where that really is.")
        a = arrow(mes.rows[0], test.rows[0], TEAL, "test server", 14)
        self.play(GrowArrow(a.arr), FadeIn(a.text), run_time=0.5)
        self.win("CREATE SYNONYM dbo.ErpStock FOR [ERP_TEST].dbo.Stock: one script per environment.")
        b = arrow(mes.rows[0], prod.rows[0], ORANGE, "plant", 14)
        self.play(FadeOut(a), GrowArrow(b.arr), FadeIn(b.text), run_time=0.5)
        self.say("In the plant, the same script with another name. The forty queries never change.")
        inj = mono("PointAt(\"Erp]; DROP TABLE dbo.Orders; --\")", 16, RED).move_to([0, -2.3, 0])
        self.show(inj)
        self.warn("A name cannot be a parameter, so it is pasted into SQL: allow only plain names.")

        self.recap([
            "Code uses local names; synonyms point them at the real database.",
            "A synonym is checked when used, not when created.",
            "Database names are pasted into SQL: validate with a whitelist regex.",
            "Move all synonyms in one transaction.",
        ])


class M38E2(Deep):
    title = "38 · Exercise 2 · Two databases, one transaction"
    goal = "Ship a pallet: a row in the MES, and the parts off the ERP's stock. Both or neither."
    parts = ["Two separate calls", "Two connection strings", "One connection", "Remember"]

    def stage(self):
        srv = server("one SQL Server instance", (0, 0.25), 11.0, 3.1)
        mes = db("MES", BLUE, w=3.6, h=1.4, at=(-3.0, 0.3), rows=["dbo.Shipments"])
        erp = db("ERP", ORANGE, w=3.6, h=1.4, at=(3.0, 0.3), rows=["dbo.Stock"])
        return srv, mes, erp

    def story(self):
        self.part()
        srv, mes, erp = self.stage()
        self.show(srv, mes, erp)
        ok = mono("INSERT shipment: committed", 15, GREEN).next_to(mes, DOWN, buff=0.25)
        bad = mono("UPDATE stock: timeout", 15, RED).next_to(erp, DOWN, buff=0.25)
        self.show(ok)
        self.show(bad)
        self.warn("The MES says shipped. The ERP still sells the parts that are on the truck.")

        self.part()
        srv, mes, erp = self.stage()
        self.show(srv, mes, erp)
        dtc = box("MSDTC", RED, w=2.0, h=0.7, size=18).move_to([0, -1.8, 0])
        c1 = arrow(dtc, mes, RED)
        c2 = arrow(dtc, erp, RED)
        self.show(dtc)
        self.play(GrowArrow(c1), GrowArrow(c2), run_time=0.5)
        self.say("TransactionScope with two connection strings: 'two resources', so it calls MSDTC.")
        self.warn("A Windows service, firewall rules, locks held across round trips. Or, on .NET 10, an exception.")

        self.part()
        srv, mes, erp = self.stage()
        self.show(srv, mes, erp)
        conn = box("one connection, one transaction", GREEN, w=5.0, h=0.7, size=17).move_to([0, -1.7, 0])
        self.show(conn)
        a1 = arrow(conn, mes.rows[0], GREEN)
        a2 = arrow(conn, erp.rows[0], GREEN, "via dbo.ErpStock", 14)
        self.play(GrowArrow(a1), GrowArrow(a2.arr), FadeIn(a2.text), run_time=0.5)
        self.win("Same instance: one ordinary local transaction covers both databases.")
        self.say("UPDATE changed 0 rows, or CHECK failed (547)? Roll back: neither happened.")

        self.recap([
            "One instance, one connection: a local transaction across its databases.",
            "Two connection strings in a TransactionScope: MSDTC.",
            "Let the UPDATE and the CHECK decide, not a SELECT before it.",
            "Roll back on 547 or 0 rows; let other errors fly.",
        ])


class M38E3(Deep):
    title = "38 · Exercise 3 · Keep a copy in sync"
    goal = "The ERP keeps a copy of the MES orders, up to date within a minute."
    parts = ["'Changed since last run'", "Change tracking", "Version with the data", "Remember"]

    def story(self):
        self.part()
        t = table_rows(["Id  Qty  LastModified", "1   500  06:00:00", "2   300  06:00:00  <- same second", "3  1000  05:58:12", "4   (deleted)"], at=(0, 0.6))
        self.show(t)
        self.warn("WHERE LastModified > @lastRun: deleted rows never arrive. Same-second rows are skipped.")
        self.warn("And @lastRun saved before or after the copy? A crash loses or repeats changes.")

        self.part()
        log = table_rows(["CHANGETABLE(CHANGES dbo.Orders, 41)", "Id  Op  Version", "1   U   43", "5   I   44", "4   D   45"], at=(-2.6, 0.6))
        self.show(log)
        cur = box("current version 45", TEAL, w=3.4, h=0.7, size=17).move_to([3.4, 1.2, 0])
        self.show(cur)
        self.say("SQL Server records which KEYS changed, and how, since any version number.")
        self.say("Order 1 changed three times? One row. Deleted? A D row, with only the key.")
        snap = mono("read both in ONE snapshot transaction", 16, YELLOW).move_to([3.4, 0.2, 0])
        self.show(snap)

        self.part()
        mes = db("MES", BLUE, w=3.0, h=1.5, at=(-4.2, 0.4), rows=["dbo.Orders", "CHANGETABLE"])
        erp = db("ERP", ORANGE, w=3.8, h=1.9, at=(3.4, 0.4), rows=["dbo.OrderCopy", "dbo.SyncState = 45"])
        self.show(mes, erp)
        a = arrow(mes, erp, GREEN, "3 changes, version 45", 14)
        self.play(GrowArrow(a.arr), FadeIn(a.text), run_time=0.5)
        frame = SurroundingRectangle(erp.rows, color=GREEN, buff=0.1)
        self.play(Create(frame), run_time=0.4)
        self.win("Copy and version commit TOGETHER, in the target. Crash? Next run starts from 41 again.")
        self.say("Upsert and delete-if-exists: applying the same changes twice gives the same copy.")
        self.say("Version older than the oldest history kept? Start again from a full copy.")

        self.recap([
            "Change tracking: which keys changed (I, U, D) since a version.",
            "Current version and changes from the same snapshot.",
            "Store the version in the target, in the data's transaction.",
            "Idempotent apply; full reload when history is gone.",
        ])


def table_rows(lines, at=(0, 0), size=17):
    head = mono(lines[0], size, DIM)
    body = [mono(l, size, FG) for l in lines[1:]]
    g = VGroup(head, *body).arrange(DOWN, buff=0.12, aligned_edge=LEFT)
    panel = RoundedRectangle(corner_radius=0.12, width=g.width + 0.5, height=g.height + 0.35,
                             stroke_color=BLUE, stroke_width=1.5, fill_color=PANEL, fill_opacity=1).move_to(g)
    t = VGroup(panel, g).move_to([at[0], at[1], 0])
    t.rows = body
    return t


class M38E4(Deep):
    title = "38 · Exercise 4 · Prove two systems agree"
    goal = "Month end: do the ERP's postings match what the MES produced?"
    parts = ["Every row, both sides", "Totals per day first", "Then only that day", "Remember"]

    def story(self):
        self.part()
        left = pages_grid(90, BLUE, (-3.6, 0.5))
        right = pages_grid(90, ORANGE, (3.6, 0.5))
        self.show(left, right)
        self.warn("400,000 rows from each server, compared one by one. Two days in Excel last year.")

        self.part()
        mes = table_rows(["MES day     rows  parts", "03-01       10    100", "03-02       10    100", "03-03       10    100"], at=(-3.4, 0.6))
        erp = table_rows(["ERP day     rows  parts", "03-01       10    100", "03-02        9     90", "03-03       10    102", "03-04        1     10"], at=(3.4, 0.4))
        self.show(mes, erp)
        self.say("Each server adds up its own day: GROUP BY CAST(ProducedAt AS date). A few rows travel.")
        for r in erp.rows[1:]:
            self.play(r.animate.set_color(RED), run_time=0.25)
        self.win("Three days differ. Day 3: same count, different sum. Day 4 exists only in the ERP.")

        self.part()
        mes = table_rows(["MES 03-02   id  qty", "13  10", "14  10", "15  10", "16  10"], at=(-3.4, 0.5))
        erp = table_rows(["ERP 03-02   id  qty", "13  10", "14  10", "16  10"], at=(3.4, 0.5))
        self.show(mes, erp)
        self.play(mes.rows[2].animate.set_color(RED), run_time=0.4)
        self.say("Only for the days that differ: fetch the rows, join both dictionaries in C#.")
        res = mono("15: MES 10, ERP missing", 18, RED).move_to([0, -1.9, 0])
        self.show(res)
        self.win("Ids from BOTH sides: a full outer join. One side missing is null.")

        self.recap([
            "Compare aggregates first: count AND sum, per day.",
            "Each database computes its own totals.",
            "Drill down only where the totals differ.",
            "Keys from both sides; a day or row on one side only matters most.",
        ])


def pages_grid(n, color, at):
    g = VGroup(*[Square(side_length=0.2, stroke_color=color, stroke_width=1, fill_color=color, fill_opacity=0.25) for _ in range(n)])
    return g.arrange_in_grid(cols=15, buff=0.05).move_to([at[0], at[1], 0])


class M38E5(Deep):
    title = "38 · Exercise 5 · Choose where each read goes"
    goal = "A readable secondary takes the reports off the primary. Not every read can use it."
    parts = ["The replica lags", "Read your own writes", "The rules", "Remember"]

    def story(self):
        self.part()
        lanes = Lanes(["primary", "replica"], 10, x0=-4.0, x1=6.0, top=1.0, gap=1.3)
        self.show(lanes)
        w = lanes.mark(3, "order 5 released", GREEN, lanes=1)
        self.show(w)
        r = lanes.bar(1, 0.5, 5, "has data up to 3 s ago", ORANGE)
        self.grow(r)
        self.say("The replica is a copy, applied a little later. Usually under a second; sometimes minutes.")

        self.part()
        lanes = Lanes(["operator", "replica has"], 10, x0=-4.0, x1=6.0, top=1.0, gap=1.3)
        self.show(lanes)
        self.grow(lanes.bar(0, 1, 2, "write", BLUE), lanes.bar(0, 2.5, 3.5, "refresh", RED))
        self.grow(lanes.bar(1, 0, 4.5, "up to the write minus lag", ORANGE))
        self.warn("The operator refreshes 1 s after saving. The replica is 3 s behind: the order is not there yet.")
        self.win("Wrote less than 'lag' ago? Read the primary until the replica has caught up.")

        self.part()
        rules = VGroup(
            label("MustBeCurrent  (ship, book, promise)      ->  primary", 19, BLUE),
            label("lag unknown, or above the maximum          ->  primary", 19, BLUE),
            label("this session wrote no longer ago than lag  ->  primary", 19, BLUE),
            label("everything else (dashboards, reports)      ->  replica", 19, GREEN),
        ).arrange(DOWN, buff=0.3, aligned_edge=LEFT).move_to([0, 0.5, 0])
        for r in rules:
            self.show(r, t=0.35)
        conn = mono("ApplicationIntent=ReadOnly  ->  the listener sends you to a secondary", 16, DIM).move_to([0, -1.6, 0])
        self.show(conn)

        self.recap([
            "Decide per read, not per application.",
            "Decisions read the primary; displays may read the replica.",
            "Read your own writes: compare time since the write with the lag.",
            "Unknown lag means: assume the worst.",
        ])


class M38E6(Deep):
    title = "38 · Exercise 6 · Join two servers in code"
    goal = "Order progress: customer and quantity from the ERP, parts produced from the MES."
    parts = ["One query per order", "All ids at once", "Chunks, then a dictionary", "Remember"]

    def story(self):
        self.part()
        app = box("report", BLUE, w=2.0, h=0.8, size=18).move_to([-4.0, 0.4, 0])
        erp = db("ERP server", ORANGE, w=2.6, h=1.2, at=(4.0, 0.4))
        self.show(app, erp)
        arrows = VGroup(*[Arrow([-2.9, 1.0 - k * 0.3, 0], [2.6, 1.0 - k * 0.3, 0], buff=0, stroke_width=2, color=RED, tip_length=0.12) for k in range(5)])
        self.play(LaggedStart(*[GrowArrow(a) for a in arrows], lag_ratio=0.2), run_time=1.0)
        self.warn("3,000 orders: 3,000 round trips. The N+1 problem, across a network.")

        self.part()
        q = mono("WHERE Id IN @ids   ->   @ids1, @ids2, ... @ids3000", 18, FG).move_to([0, 1.0, 0])
        self.show(q)
        err = mono("8003: too many parameters (max 2,100)", 18, RED).move_to([0, 0.0, 0])
        self.show(err)
        self.warn("Fine in test with 50 orders. Fails in production on the first busy day.")

        self.part()
        chunks = VGroup(*[box(t, GREEN, w=2.4, h=0.7, size=16) for t in ("ids 1-1000", "1001-2000", "2001-3000")]).arrange(RIGHT, buff=0.35).move_to([0, 1.3, 0])
        self.show(chunks)
        self.say("Distinct ids, a thousand per query, all on one connection.")
        dict_ = table_rows(["Dictionary<int, ErpOrder>", "10 -> Acme, 250", "11 -> Bosch, 100", "12 -> Acme, 70"], at=(-3.0, -0.8))
        mesr = table_rows(["MES produced", "10  100", "11  120", "77    5"], at=(3.2, -0.8))
        self.show(dict_, mesr)
        self.play(mesr.rows[2].animate.set_color(YELLOW), run_time=0.4)
        self.win("Join with TryGetValue. Order 77 is not in the ERP: list it, marked. Never drop it.")

        self.recap([
            "Ask each server for exactly what you need.",
            "Chunk long id lists: 2,100 parameters per request at most.",
            "Join in C# with a dictionary, in one pass.",
            "Rows without a partner are shown, not hidden.",
        ])
